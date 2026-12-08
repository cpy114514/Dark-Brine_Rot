using System;
using System.Collections.Generic;
using Mavis;
using UnityEngine;

/// <summary>Captures second-island milestones alongside the shared inventory.</summary>
[DisallowMultipleComponent]
public sealed class SecondIslandSaveState : MonoBehaviour
{
    const int TerrainRevision = 1;
    static readonly Vector2[] SafeSites =
    {
        new Vector2(-147.47f,1610.31f), new Vector2(-83,1709), new Vector2(-175,1825),
        new Vector2(88,1943), new Vector2(122,2055), new Vector2(-150,2191),
        new Vector2(-620,2040), new Vector2(-820,1450), new Vector2(-685,1080),
        new Vector2(-250,1110), new Vector2(450,1255), new Vector2(665,1575)
    };
    [Serializable] public sealed class Progress
    {
        public int terrainRevision;
        public List<string> defeatedEnemies = new List<string>();
        public bool roninDefeated, finishedCourse, collectedScrolls, normalGravity, courseArmed, flying, courseAssist, candyHuntStarted, secretGroveUnlocked, secretGroveRested, secretDoorInspected, secretSmallLightOwned, skyboardRallyReward, melodyGardenReward, candyHuntRewardClaimed;
        public bool bounceGardenReward, zhuBaJieDefeated, huangMeiDefeated, windwardDeliveryCompleted;
        public int hollowChapter, hollowDefeats, hollowPacksTaken;
        public int hollowLiftStop, hollowPrismSettings, hollowArchiveSteps;
        public int hollowEchoMask;
        public bool hollowEchoReward;
        public bool hollowAssisted, hollowWaymarkCopied, hollowRubbingReported, hollowRelayCalibrated;
        public int marshmallowFriendsStage;
        public SugarfordTrade.Progress sugarfordTrade;
        public ChristmasGiftHunt.Progress christmasGiftHunt;
        public int activityDiscoveryMask;
        public int rimClearedMask, rimSurveyMask;
        public float rimCrestBest;
        public float boardCooldown, flightRemaining, skyboardRallyBest;
        public int courseRow, courseBestRow, courseFalls, courseStars, courseAssistUntil, candyHuntMask, cottageHealingPacks, candyHuntSelectedStyle;
    }
    int restoredRow;
    bool restoredArmed;
    float restoredFlightRemaining;
    bool huangMeiDefeated;

    void Awake()
    {
        if (!GetComponent<SecondIslandFallRecovery>()) gameObject.AddComponent<SecondIslandFallRecovery>();
    }

    public Progress Capture()
    {
        var wristband=FindFirstObjectByType<GravityWristbandReward>();
        var board=FindFirstObjectByType<SkyboardReward>();
        var objective=GetComponent<SecondIslandObjectives>();
        var traversal=GetComponent<MarshmallowTraversal>();
        var boss=FindFirstObjectByType<PigRoninBoss>();
        var zhuBaJie=FindFirstObjectByType<ZhuBaJieBoss>();
        var huangMei=FindFirstObjectByType<HuangMeiBoss>();
        var course=board ? board.GetComponent<MarshmallowHopRecovery>() : null;
        var candyHunt=FindFirstObjectByType<CandyHuntQuest>();
        var cottage=FindFirstObjectByType<CandyHouseMarker>();
        var residents=FindFirstObjectByType<FriendlyMarshmallowVillage>();
        var rally=FindFirstObjectByType<SkyboardRingRally>();
        var melody=FindFirstObjectByType<CandyMelodyGarden>();
        var bounce=FindFirstObjectByType<CandyBounceGarden>();
        var friends=FindFirstObjectByType<MarshmallowFriendsQuest>();
        var guide=FindFirstObjectByType<IslandActivityGuide>();
        var hollow=FindFirstObjectByType<MarshmallowHollowEntrance>();
        var rim=FindFirstObjectByType<RimExpedition>();
        return new Progress {
            terrainRevision=TerrainRevision,
            defeatedEnemies=wristband ? wristband.CaptureDefeated() : new List<string>(),
            roninDefeated=(objective && objective.LegacyRoninDefeated) || (boss && boss.GetComponent<Health>().IsDead),
            zhuBaJieDefeated=zhuBaJie && zhuBaJie.GetComponent<Health>().IsDead,
            huangMeiDefeated=huangMeiDefeated || huangMei && huangMei.Health && huangMei.Health.IsDead,
            finishedCourse=objective && objective.FinishedCourse,
            collectedScrolls=board && board.CollectedScrolls>0,
            boardCooldown=board ? board.CooldownRemaining : 0,
            flying=board && board.Flying,
            flightRemaining=board && board.Flying ? board.FlightRemaining : 0,
            courseRow=course ? course.SaveRow : 0,
            courseArmed=course && course.RecoveryArmed,
            courseBestRow=course ? course.HighestRow : 0,
            courseFalls=course ? course.ConsecutiveFalls : 0,
            courseStars=course ? course.StarMask : 0,
            courseAssist=course && course.AssistanceActive,
            courseAssistUntil=course ? course.AssistUntilRow : 0,
            candyHuntStarted=candyHunt && candyHunt.Started,
            candyHuntMask=candyHunt ? candyHunt.CollectedMask : 0,
            candyHuntRewardClaimed=candyHunt && candyHunt.RewardClaimed,
            candyHuntSelectedStyle=candyHunt ? candyHunt.SelectedStyle : 0,
            cottageHealingPacks=cottage ? cottage.CollectedHealingPacks : 0,
            secretGroveUnlocked=residents && residents.Unlocked,
            secretGroveRested=residents && residents.Rested,
            secretDoorInspected=residents && residents.DoorInspected,
            secretSmallLightOwned=residents && residents.SmallLightOwned,
            skyboardRallyReward=rally && rally.RewardClaimed,
            skyboardRallyBest=rally ? rally.BestTime : 0,
            melodyGardenReward=melody && melody.RewardClaimed,
            bounceGardenReward=bounce && bounce.RewardClaimed,
            marshmallowFriendsStage=friends ? friends.Stage : 0,
            sugarfordTrade=FindFirstObjectByType<SugarfordTrade>()?.Capture(),
            christmasGiftHunt=FindFirstObjectByType<ChristmasGiftHunt>()?.Capture(),
            activityDiscoveryMask=guide ? guide.DiscoveredMask : 0,
            rimClearedMask=rim ? rim.ClearedMask : 0,
            rimSurveyMask=rim ? rim.SurveyMask : 0,
            rimCrestBest=rim ? rim.CrestBest : 0,
            windwardDeliveryCompleted=FindFirstObjectByType<WindwardSupplyRun>() is { Completed: true },
            normalGravity=MarshmallowHollowEntrance.SaveGravity(GetComponent<ThirdPersonPlayerController>(),traversal && traversal.NormalGravity),
            hollowChapter=hollow ? hollow.Chapter : 0,
            hollowLiftStop=hollow ? hollow.DeepestCheckpoint + 1 : 0,
            hollowPrismSettings=hollow ? hollow.PrismSettings : 0,
            hollowArchiveSteps=hollow ? hollow.ArchiveSteps : 0,
            hollowDefeats=hollow ? hollow.GuardianDefeats : 0,
            hollowAssisted=hollow && hollow.Assisted,
            hollowWaymarkCopied=hollow && hollow.WaymarkCopied,
            hollowPacksTaken=hollow ? hollow.PacksTaken : 0,
            hollowEchoMask=hollow ? hollow.EchoMask : 0,
            hollowEchoReward=hollow && hollow.EchoRewardTaken,
            hollowRubbingReported=hollow && hollow.RubbingReported,
            hollowRelayCalibrated=hollow && hollow.RelayCalibrated
        };
    }

    public Vector3 ResolveSavedPosition(Vector3 position, Progress progress)
    {
        if (progress != null && progress.terrainRevision >= TerrainRevision) return position;
        var world = GetComponent<MarshmallowIslandExperience>();
        var surface = world && world.surface ? world.surface.GetComponent<Collider>() : null;
        var body = GetComponent<CharacterController>();
        if (!surface || !body) return position;
        var bounds=surface.bounds;
        float sole=(body.center.y-body.height*.5f)*Mathf.Abs(transform.lossyScale.y);
        bool Find(Vector2 at, out RaycastHit hit) => surface.Raycast(
            new Ray(new Vector3(at.x,bounds.max.y+2f,at.y),Vector3.down),out hit,bounds.size.y+4f) && hit.normal.y>.55f;
        var requested=new Vector2(position.x,position.z);
        if (Find(requested,out var ground))
        {
            if (progress!=null && progress.flying && position.y+sole>ground.point.y+.2f && position.y<bounds.max.y+10f)
                return position;
            return ground.point+Vector3.up*(.12f-sole);
        }
        float nearest=float.PositiveInfinity;
        var safe=transform.position;
        foreach (var site in SafeSites)
        {
            float distance=(site-requested).sqrMagnitude;
            if (distance>=nearest || !Find(site,out var floor)) continue;
            nearest=distance;
            safe=floor.point+Vector3.up*(.12f-sole);
        }
        return safe;
    }
    public void Restore(Progress progress)
    {
        if(progress==null)return;
        var wristband=FindFirstObjectByType<GravityWristbandReward>();
        var board=FindFirstObjectByType<SkyboardReward>();
        wristband?.RestoreDefeated(progress.defeatedEnemies);
        board?.RestoreProgress(progress.collectedScrolls,progress.boardCooldown);
        board?.GetComponent<MarshmallowHopRecovery>()?.RestoreChallengeProgress(progress.courseBestRow,progress.courseFalls,progress.courseStars,progress.courseAssist,progress.courseAssistUntil);
        FindFirstObjectByType<CandyHuntQuest>()?.RestoreProgress(progress.candyHuntStarted, progress.candyHuntMask, progress.candyHuntRewardClaimed, progress.candyHuntSelectedStyle);
        FindFirstObjectByType<CandyHouseMarker>()?.RestoreHealingPacks(progress.cottageHealingPacks);
        FindFirstObjectByType<FriendlyMarshmallowVillage>()?.RestoreProgress(progress.secretGroveUnlocked, progress.secretGroveRested, progress.secretDoorInspected, progress.secretSmallLightOwned);
        FindFirstObjectByType<SkyboardRingRally>()?.RestoreProgress(progress.skyboardRallyReward, progress.skyboardRallyBest);
        FindFirstObjectByType<CandyMelodyGarden>()?.RestoreProgress(progress.melodyGardenReward);
        FindFirstObjectByType<CandyBounceGarden>()?.RestoreProgress(progress.bounceGardenReward);
        FindFirstObjectByType<MarshmallowFriendsQuest>()?.RestoreProgress(progress.marshmallowFriendsStage);
        FindFirstObjectByType<IslandActivityGuide>()?.RestoreProgress(progress.activityDiscoveryMask);
        FindFirstObjectByType<RimExpedition>()?.RestoreProgress(progress.rimClearedMask, progress.rimSurveyMask, progress.rimCrestBest);
        FindFirstObjectByType<WindwardSupplyRun>()?.RestoreProgress(progress.windwardDeliveryCompleted);
        FindFirstObjectByType<SugarfordTrade>()?.RestoreProgress(progress.sugarfordTrade);
        FindFirstObjectByType<ChristmasGiftHunt>()?.RestoreProgress(progress.christmasGiftHunt);
        FindFirstObjectByType<MarshmallowHollowEntrance>()?.RestoreProgress(progress.hollowChapter,progress.hollowDefeats,
            progress.hollowAssisted,progress.hollowWaymarkCopied,progress.hollowPacksTaken,progress.hollowEchoMask,progress.hollowEchoReward,
            progress.hollowRubbingReported,progress.hollowRelayCalibrated,progress.hollowLiftStop,
            progress.hollowPrismSettings,progress.hollowArchiveSteps);
        GetComponent<SecondIslandObjectives>()?.RestoreProgress(progress.finishedCourse,progress.roninDefeated);
        var gravity=GetComponent<GravityWristbandAbility>();
        if(gravity && gravity.Owned)gravity.SetNormalGravity(progress.normalGravity);
        else GetComponent<MarshmallowTraversal>()?.SetNormalGravity(progress.normalGravity);
        if(progress.roninDefeated)
        {
            var boss=FindFirstObjectByType<PigRoninBoss>();
            if(boss){var health=boss.GetComponent<Health>();if(health)health.currentHealth=0;boss.gameObject.SetActive(false);}
        }
        if(progress.zhuBaJieDefeated)FindFirstObjectByType<ZhuBaJieBoss>()?.RestoreDefeated();
        huangMeiDefeated=progress.huangMeiDefeated;
        if(huangMeiDefeated)FindFirstObjectByType<HuangMeiBoss>()?.RestoreDefeated();
        restoredRow=Mathf.Clamp(progress.courseRow,0,22);
        restoredArmed=progress.courseArmed;
        restoredFlightRemaining=progress.flying ? progress.flightRemaining : 0;
    }
    public void RestoreCoursePosition()
    {
        if(restoredRow<=0)return;
        var board=FindFirstObjectByType<SkyboardReward>();
        board?.GetComponent<MarshmallowHopRecovery>()?.RestoreRow(restoredRow,restoredArmed);
        restoredRow=0;
    }
    public void RestoreFlight()
    {
        if(restoredFlightRemaining<=0)return;
        FindFirstObjectByType<SkyboardReward>()?.RestoreFlight(restoredFlightRemaining);
        restoredFlightRemaining=0;
    }
}

