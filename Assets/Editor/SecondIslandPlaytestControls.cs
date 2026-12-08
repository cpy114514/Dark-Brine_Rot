#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;

// Editor controls for checking gameplay when a remote keyboard cannot reach Game View.
public sealed class SecondIslandPlaytestControls : EditorWindow
{
    sealed class HeldInput
    {
        public ButtonControl button;
        public double start, end;
        public bool pressed;
    }
    static readonly List<HeldInput> held=new List<HeldInput>();

    [MenuItem("Dark Brine/Playtest/Controls")]
    static void Open()
    {
        var window=GetWindow<SecondIslandPlaytestControls>(true,"Island Playtest");
        window.minSize=new Vector2(280,230);
    }
    void OnGUI()
    {
        EditorGUILayout.LabelField("Second Island input checks",EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("Play mode only. These buttons send ordinary input into the game. They do not change progress or grant items.",MessageType.Info);
        using(new EditorGUI.DisabledScope(!EditorApplication.isPlaying))
        {
            if(GUILayout.Button("F - Interact",GUILayout.Height(28)))KeyPress(Key.F,.18f);
            if(GUILayout.Button("B - Change gravity",GUILayout.Height(28)))KeyPress(Key.B,.18f);
            if(GUILayout.Button("W - Walk forward for 2 seconds",GUILayout.Height(28)))KeyPress(Key.W,2f);
            if(GUILayout.Button("Space - Jump",GUILayout.Height(28)))KeyPress(Key.Space,.18f);
            if(GUILayout.Button("Left mouse - Attack",GUILayout.Height(28)))Send(Mouse.current?.leftButton,.18f);
            if(GUILayout.Button("H - Use a healing pack",GUILayout.Height(28)))KeyPress(Key.H,.18f);
            if(GUILayout.Button("Enter - Confirm or respawn",GUILayout.Height(28)))KeyPress(Key.Enter,.18f);
            if(GUILayout.Button("Reset the follow camera",GUILayout.Height(28)))
            {
                var player=Object.FindFirstObjectByType<ThirdPersonPlayerController>();
                if(player)player.RestoreSavedPose(player.transform.position,player.transform.rotation);
                FocusGame();
            }
        }
    }
    static void KeyPress(Key key,float seconds)=>Send(Keyboard.current?[key],seconds);
    static void Send(ButtonControl button,float seconds)
    {
        if(!EditorApplication.isPlaying||button==null)return;
        FocusGame();
        double now=EditorApplication.timeSinceStartup;
        held.Add(new HeldInput{button=button,start=now+.2,end=now+.2+seconds});
        EditorApplication.update-=Tick;EditorApplication.update+=Tick;
    }
    static void FocusGame()
    {
        foreach(var window in Resources.FindObjectsOfTypeAll<EditorWindow>())
            if(window.GetType().Name=="GameView"){window.Focus();break;}
        Cursor.lockState=GameControls.MenusOpen||Time.timeScale<=0?CursorLockMode.None:CursorLockMode.Locked;
    }
    static void Tick()
    {
        double now=EditorApplication.timeSinceStartup;
        bool changed=false;
        for(int i=held.Count-1;i>=0;i--)
        {
            var input=held[i];
            if(!EditorApplication.isPlaying||now>=input.end)
            {
                changed|=input.pressed;
                held.RemoveAt(i);
            }
            else if(!input.pressed&&now>=input.start)
            {
                input.pressed=true;changed=true;
            }
        }
        if(changed)
        {
            var keys=new List<Key>();bool attack=false;
            foreach(var input in held)
                if(input.pressed)
                {
                    if(input.button is KeyControl key)keys.Add(key.keyCode);
                    else if(input.button==Mouse.current?.leftButton)attack=true;
                }
            if(Keyboard.current!=null)InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(keys.ToArray()));
            if(Mouse.current!=null)InputSystem.QueueStateEvent(Mouse.current,new MouseState{position=Mouse.current.position.ReadValue()}.WithButton(MouseButton.Left,attack));
        }
        if(held.Count==0)EditorApplication.update-=Tick;
    }
}
#endif
