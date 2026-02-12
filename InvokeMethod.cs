// Reference: https://github.com/fifty-six/HollowKnight.Vasi/blob/master/Vasi/InvokeMethod.cs

using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using System;
using UnityEngine;

namespace ThreadspunWraithPhantomOverhaul;

public class InvokeMethod : FsmStateAction {
    private readonly Action _action;

    public InvokeMethod(Action action)
    {
        _action = action;
    }

    public override void OnEnter() {
        _action.Invoke();

        Finish();
    }
}