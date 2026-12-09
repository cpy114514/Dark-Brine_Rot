using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Mavis
{
    // Actual island triangles projected to XZ. No extra render camera, shader or texture assets.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class IslandMapGraphic : MaskableGraphic
    {
        readonly List<ProceduralIsland> islands = new List<ProceduralIsland>();
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<int> triangles = new List<int>();
        readonly List<int> submeshTriangles = new List<int>();
        const int CandyGrid = 48;
        readonly List<Vector3> candyPoints = new List<Vector3>();
        readonly List<bool> candyHits = new List<bool>();
        float candyMinHeight, candyMaxHeight;
        public Vector2 WorldCenter { get; private set; }
        public float WorldSpan { get; private set; } = 100f;
        float waterHeight;
        public int IslandCount => islands.Count;
        public void Refresh(Vector3 player, bool frameRim = false)
        {
            islands.Clear();
            Bounds bounds = new Bounds(player, Vector3.zero);
            bool found = false;
            foreach (var island in FindObjectsByType<ProceduralIsland>(FindObjectsSortMode.None))
            {
                if (!island.isActiveAndEnabled) continue;
                var renderer = island.GetComponent<MeshRenderer>();
                var mesh = island.GetComponent<MeshFilter>();
                if (renderer == null || mesh == null || mesh.sharedMesh == null) continue;
                islands.Add(island);
                if (!found) { bounds = renderer.bounds; found = true; }
                else bounds.Encapsulate(renderer.bounds);
            }
            candyPoints.Clear();
            candyHits.Clear();
            // The second island is an authored mesh rather than a ProceduralIsland.
            // Sample its real collider from above to preserve its outline and relief.
            var experience = FindFirstObjectByType<MarshmallowIslandExperience>();
            if (!found && experience != null && experience.gameObject.scene.path == "Assets/Scenes/Second Island/Second Island.unity" &&
                experience.surface != null && experience.surface.TryGetComponent<Collider>(out var candyCollider))
            {
                Bounds candyBounds = candyCollider.bounds;
                candyMinHeight = float.PositiveInfinity;
                candyMaxHeight = float.NegativeInfinity;
                for (int z = 0; z <= CandyGrid; z++)
                for (int x = 0; x <= CandyGrid; x++)
                {
                    var origin = new Vector3(Mathf.Lerp(candyBounds.min.x, candyBounds.max.x, x / (float)CandyGrid),
                        candyBounds.max.y + 1f, Mathf.Lerp(candyBounds.min.z, candyBounds.max.z, z / (float)CandyGrid));
                    bool hit = candyCollider.Raycast(new Ray(origin, Vector3.down), out var sample, candyBounds.size.y + 2f);
                    candyHits.Add(hit);
                    candyPoints.Add(hit ? sample.point : origin);
                    if (!hit) continue;
                    candyMinHeight = Mathf.Min(candyMinHeight, sample.point.y);
                    candyMaxHeight = Mathf.Max(candyMaxHeight, sample.point.y);
                }
                bounds = candyBounds;
                found = true;
                // The authored island mesh extends far beyond the playable
                // camps. Frame actual destinations so nearby icons remain legible.
                var reward=FindFirstObjectByType<GravityWristbandReward>();
                if(!frameRim && reward && reward.CampCount>0)
                {
                    bounds=new Bounds(player,Vector3.zero);
                    for(int i=0;i<reward.CampCount;i++)if(reward.CampMapAnchor(i))bounds.Encapsulate(reward.CampMapAnchor(i).position);
                    bounds.Encapsulate(reward.transform.position);
                    var board=FindFirstObjectByType<SkyboardReward>();
                    if(board)foreach(Transform row in board.transform)if(row.name.StartsWith("Row ") && row.childCount>0){bounds.Encapsulate(row.GetChild(0).position);break;}
                    var boss=FindFirstObjectByType<ZhuBaJieBoss>();if(boss)bounds.Encapsulate(boss.transform.position);
                    var huangMei=FindFirstObjectByType<HuangMeiBoss>();
                    if(huangMei && huangMei.Health && !huangMei.Health.IsDead)bounds.Encapsulate(huangMei.transform.position);
                    var hunt=FindFirstObjectByType<CandyHuntQuest>();
                    if(hunt && hunt.fairy)bounds.Encapsulate(hunt.fairy.position);
                    if(hunt && hunt.NextTarget)bounds.Encapsulate(hunt.NextTarget.position);
                    var cottage=FindFirstObjectByType<CandyHouseMarker>();
                    if(cottage)bounds.Encapsulate(cottage.transform.position);
                    var hollow=FindFirstObjectByType<MarshmallowHollowEntrance>();
                    if(hollow && hollow.EntranceReady) bounds.Encapsulate(hollow.transform.position);
                    if(hollow && hollow.RubbingReported && hollow.RelayTarget)
                        bounds.Encapsulate(hollow.RelayTarget.position);
                    var rally=FindFirstObjectByType<SkyboardRingRally>();
                    if(rally && rally.StartMarker)bounds.Encapsulate(rally.StartMarker.position);
                    var melody=FindFirstObjectByType<CandyMelodyGarden>();
                    if(melody && melody.MapAnchor)bounds.Encapsulate(melody.MapAnchor.position);
                    var bounce=FindFirstObjectByType<CandyBounceGarden>();
                    if(bounce && bounce.MapAnchor)bounds.Encapsulate(bounce.MapAnchor.position);
                    var friends=FindFirstObjectByType<MarshmallowFriendsQuest>();
                    if(friends && friends.MapAnchor)bounds.Encapsulate(friends.MapAnchor.position);
                    var delivery=FindFirstObjectByType<WindwardSupplyRun>();
                    if(delivery && delivery.MapAnchor)bounds.Encapsulate(delivery.MapAnchor.position);
                    var trade = FindFirstObjectByType<SugarfordTrade>();
                    if (trade)
                    {
                        if (trade.Merchant) bounds.Encapsulate(trade.Merchant.position);
                        if (trade.TrackedTarget) bounds.Encapsulate(trade.TrackedTarget.position);
                    }
                }
            }
            // Include an offshore player without changing the map's north-up orientation.
            bounds.Encapsulate(player);
            WorldCenter = new Vector2(bounds.center.x, bounds.center.z);
            WorldSpan = Mathf.Max(candyPoints.Count>0 ? 450f : 100f, Mathf.Max(bounds.size.x, bounds.size.z) * (candyPoints.Count>0 ? 1.25f : 1.15f));
            var ocean = FindFirstObjectByType<OceanWorld>();
            waterHeight = ocean != null ? ocean.oceanHeight : 0f;
            SetVerticesDirty();
        }
        public Vector2 WorldToMap(Vector3 world)
        {
            return new Vector2((world.x - WorldCenter.x) / WorldSpan * rectTransform.rect.width,
                (world.z - WorldCenter.y) / WorldSpan * rectTransform.rect.height);
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect rect = rectTransform.rect;
            float scaleX=rect.width/WorldSpan,scaleY=rect.height/WorldSpan;
            foreach (var island in islands)
            {
                if (island == null) continue;
                var mesh = island.GetComponent<MeshFilter>().sharedMesh;
                if (mesh == null) continue;
                mesh.GetVertices(vertices);
                triangles.Clear();
                if(mesh.subMeshCount==1)mesh.GetTriangles(triangles,0);
                else for(int submesh=0;submesh<mesh.subMeshCount;submesh++)
                {mesh.GetTriangles(submeshTriangles,submesh);triangles.AddRange(submeshTriangles);}
                int start = vh.currentVertCount;
                // Unity UI uses 16-bit indices; gracefully omit excessive geometry.
                if (start + vertices.Count >= 65000) continue;
                float peak = Mathf.Max(waterHeight + 1f, island.GetComponent<MeshRenderer>().bounds.max.y);
                Matrix4x4 matrix=island.transform.localToWorldMatrix;
                for (int i = 0; i < vertices.Count; i++)
                {
                    var world = matrix.MultiplyPoint3x4(vertices[i]);
                    float elevation = Mathf.Clamp01((world.y - waterHeight) / (peak - waterHeight));
                    Color terrain = GameUITheme.Gray(Mathf.Lerp(.68f,.38f,elevation));
                    if (world.y < waterHeight) terrain = GameUITheme.Gray(.12f);
                    else if (elevation < .16f) terrain = GameUITheme.Gray(.83f);
                    terrain.a = 1f;
                    vh.AddVert(new Vector2((world.x-WorldCenter.x)*scaleX,(world.z-WorldCenter.y)*scaleY), terrain, Vector2.zero);
                }
                for (int i = 0; i < triangles.Count; i += 3)
                    vh.AddTriangle(start + triangles[i], start + triangles[i + 1], start + triangles[i + 2]);
            }
            if (candyPoints.Count != (CandyGrid + 1) * (CandyGrid + 1)) return;
            int candyStart = vh.currentVertCount;
            for (int i = 0; i < candyPoints.Count; i++)
            {
                Vector3 world = candyPoints[i];
                float elevation = Mathf.InverseLerp(candyMinHeight, candyMaxHeight, world.y);
                Color terrain = GameUITheme.Gray(Mathf.Lerp(.66f,.34f,elevation));
                vh.AddVert(new Vector2((world.x - WorldCenter.x) * scaleX, (world.z - WorldCenter.y) * scaleY), terrain, Vector2.zero);
            }
            for (int z = 0; z < CandyGrid; z++)
            for (int x = 0; x < CandyGrid; x++)
            {
                int a = z * (CandyGrid + 1) + x, b = a + 1, c = a + CandyGrid + 1, d = c + 1;
                if (candyHits[a] && candyHits[c] && candyHits[b]) vh.AddTriangle(candyStart + a, candyStart + c, candyStart + b);
                if (candyHits[b] && candyHits[c] && candyHits[d]) vh.AddTriangle(candyStart + b, candyStart + c, candyStart + d);
            }
        }
    }
}
