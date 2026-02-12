// Reference: https://github.com/fifty-six/HollowKnight.Vasi/blob/master/Vasi/InvokeCoroutine.cs

using System;
using System.Collections;
using HutongGames.PlayMaker;

namespace ThreadspunWraithPhantomOverhaul;

public class InvokeCoroutine(Func<IEnumerator> coroutine, bool wait) : FsmStateAction {
    private readonly Func<IEnumerator> _coroutine = coroutine;
    private readonly bool _wait = wait;

    private IEnumerator Coroutine() {
        yield return _coroutine.Invoke();

        Finish();
    }

    public override void OnEnter() {
        Fsm.Owner.StartCoroutine(_wait ? Coroutine() : _coroutine.Invoke());

        if (!_wait) Finish();
    }
}