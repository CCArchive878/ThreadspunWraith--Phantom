using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using HarmonyLib.Tools;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using HutongGames.PlayMaker.Ecosystem.Utils;
using Silksong.AssetHelper.ManagedAssets;
using Silksong.FsmUtil;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using TeamCherry.SharedUtils;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ThreadspunWraithPhantomOverhaul;
internal class FleetingWraith : MonoBehaviour
{
    ManualLogSource l = BepInEx.Logging.Logger.CreateLogSource("ComponentLogger");

    private PlayMakerFSM _control = null!;
    private Transform _heroTransform = null!;
    private GameObject _hero = null!;

    private ManagedAsset<GameObject> _wraith;
    private ManagedAsset<GameObject> _chargeBomb;
    private ManagedAsset<GameObject> _explosion;
    private ManagedAsset<GameObject> _stompWave;
    private ManagedAsset<GameObject> _chargeGrind;
    private ManagedAsset<GameObject> _flintEffects;
    private GameObject? spawnedWraith;
    private GameObject? spawnedExplosion;
    private GameObject? spawnedBomb;
    private GameObject? spawnedWave;
    private GameObject? spawnedGrind;
    private GameObject? spawnedFlint;


    private void Awake()
    {
        var l = BepInEx.Logging.Logger.CreateLogSource("ComponentLogger");

        _wraith = ManagedAsset<GameObject>.FromNonSceneAsset(
            assetName: "Assets/Prefabs/Hornet Enemies/Wraith.prefab",
            bundleName: "localpoolprefabs_assets_areadustmaze");

        _chargeBomb = ManagedAsset<GameObject>.FromNonSceneAsset(
        assetName: "Assets/Prefabs/Hornet Bosses/Last Judge Charge Bomb.prefab",
        bundleName: "localpoolprefabs_assets_areacoral");

        _explosion = ManagedAsset<GameObject>.FromNonSceneAsset(
        assetName: "Assets/Prefabs/Enemies/Generic Attacks/Last Judge Explosion.prefab",
        bundleName: "localpoolprefabs_assets_areacoral");

        _stompWave = ManagedAsset<GameObject>.FromNonSceneAsset(
        assetName: "Assets/Prefabs/Hornet Bosses/Last Judge Stomp Wave.prefab",
        bundleName: "localpoolprefabs_assets_areacoral");

        _chargeGrind = ManagedAsset<GameObject>.FromSceneAsset(
           sceneName: "coral_judge_arena",
           objPath: "Boss Scene/Last Judge/Charge Grind");

        _flintEffects = ManagedAsset<GameObject>.FromNonSceneAsset(
            assetName: "Assets/Prefabs/Effects/Hornet_FX/Flint Effects.prefab",
            bundleName: "localpoolprefabs_assets_shared");

        StartCoroutine(SpawnAssetRoutine());
    }

    /// <summary>
    /// Apply the default textures of the boss. Used for repeated attempts at the modded boss.
    /// </summary>
    private void ResetTextures()
    {
        var sprite = GetComponent<tk2dSprite>();
        var cln = sprite.Collection;
        for (int materialIndex = 0; materialIndex < 3; materialIndex++)
        {
            cln.materials[materialIndex].mainTexture = AssetManager.Get<Texture2D>($"atlas{materialIndex}");
        }
    }

    /// <summary>
    /// Apply the custom textures used by Fleeting Phantom.
    /// </summary>
    private void ChangeTextures()
    {
        var sprite = GetComponent<tk2dSprite>();
        var cln = sprite.Collection;
        for (int materialIndex = 0; materialIndex < 3; materialIndex++)
        {
            cln.materials[materialIndex].mainTexture = AssetManager.Get<Texture2D>($"atlasF{materialIndex}");
        }
    }

    private IEnumerator SpawnAssetRoutine()
    {
        _wraith.Load();
        _explosion.Load();
        _stompWave.Load();
        _chargeBomb.Load();
        _chargeGrind.Load();
        _flintEffects.Load();
        yield return new WaitUntil(() => _wraith.IsLoaded && _explosion.IsLoaded && _stompWave.IsLoaded && _chargeBomb.IsLoaded && _chargeGrind.IsLoaded && _flintEffects.IsLoaded);

        if (_wraith.Handle.OperationException != null)
        {
            l.LogError($"Error loading asset: {_wraith.Handle.OperationException}");
            yield break;
        }
        if (_explosion.Handle.OperationException != null)
        {
            l.LogError($"Error loading asset: {_explosion.Handle.OperationException}");
            yield break;
        }
        if (_stompWave.Handle.OperationException != null)
        {
            l.LogError($"Error loading asset: {_stompWave.Handle.OperationException}");
            yield break;
        }
        if (_chargeBomb.Handle.OperationException != null)
        {
            l.LogError($"Error loading asset: {_chargeBomb.Handle.OperationException}");
            yield break;
        }
        if (_chargeGrind.Handle.OperationException != null)
        {
            l.LogError($"Error loading asset: {_chargeGrind.Handle.OperationException}");
            yield break;
        }
        if (_flintEffects.Handle.OperationException != null)
        {
            l.LogError($"Error loading asset: {_flintEffects.Handle.OperationException}");
            yield break;
        }

        spawnedWraith = _wraith.InstantiateAsset();
        spawnedBomb = _chargeBomb.InstantiateAsset();
        spawnedWave = _stompWave.InstantiateAsset();
        spawnedGrind = _chargeGrind.InstantiateAsset();
        spawnedFlint = _flintEffects.InstantiateAsset();
        Destroy(spawnedFlint.GetComponent<AutoRecycleSelf>());
        spawnedFlint.name = "Cutscene Flint";

        GameObject spawnedEx = _explosion.InstantiateAsset(); //AutoRecycleSelf component on this prefab is an issue. . .
        spawnedEx.SetActive(false);
        var justInCase = Instantiate(spawnedEx); // . . .Easiest solution I found was to instnatiate it again. Silly, but it works.
        justInCase.GetComponent<AutoRecycleSelf>().enabled = false;
        justInCase.SetActive(true);
        //when turning on: get component damagehero and circlecollider2d in child "damage", set both to true. leave damageenemies as false.
        spawnedWraith.name = "Mist Wraith";
        justInCase.name = "Throw Explosion";
        spawnedExplosion = justInCase;
        spawnedBomb.name = "Charge Bomb";
        spawnedWave.name = "Stomp Wave";
        spawnedGrind.name = "Charge Grind";
        spawnedGrind.SetActive(true);
        BombPrep();

        spawnedWraith.SetActive(false);
        spawnedWraith.AddComponent<WraithAdds>();
        spawnedBomb.SetActive(false);
        spawnedWave.SetActive(false);
        spawnedGrind.SetActive(false);
    }

    /// <summary>
    /// Prepares the Charge Bomb asset for use in Phantom's arena. This is basically deprecated, but I'm scared to remove it for no reason.
    /// </summary>
    private void BombPrep()
    {
        var BombGO = spawnedBomb;
        var bombControl = BombGO.LocateMyFSM("Control");
        FsmUtil.GetState(bombControl, "Antic").Actions[2].enabled = false;

        ResetTextures();
        SetupBoss();

    }

    private void SetupBoss()
    {
        GetComponents();
        IncreaseHealth();
        ModifyDamage();
        RemoveStuns(); //wanted this to be called for phase 2 but it causes issues after dying to P3. Therefore it's here instead.

        //MODIFY FSM FOR PHASE 1 && GENERAL USE
        ShortenIdle();
        CreateDash();
        HopThrow();
        DragoonParry();
        StabStitch();
        PrepFleetingPhantom();


        //Pick HP value for Phase Two activation
        foreach (var action in FsmUtil.GetState(_control, "Rage?").Actions)
        {
            if (action is CompareHP hp)
            {
                hp.integer2 = 390;
            }
        }

        //Set up Phase 2 activation state
        var p2StartState = _control.FsmStates.FirstOrDefault(state => state.name == "Dragoon Rage");
        FsmUtil.AddAction(p2StartState, new InvokeMethod(ModifyPhase2));
        FsmUtil.ChangeTransition(p2StartState, "FINISHED", "Roar End"); //skip the Phase Two scream

        //Remove (non-parry) dragoon options
        var d = FsmUtil.GetState(_control, "Dragoon?");
        if (d != null)
        {
            d.Actions = new FsmStateAction[] { new NextFrameEvent { sendEvent = FsmEvent.GetFsmEvent("FINISHED") } };
        }

    }



    private void GetComponents()
    {
        _control = gameObject.LocateMyFSM("Control");
        _heroTransform = HeroController.instance.transform;
        _hero = HeroController.instance.gameObject;
    }

    private void IncreaseHealth()
    { //approx. 1200 for all three phases rn. Val below is for P1 & 2, 3 is handled elsewhere. Is 650 total health in vanilla game, multipliers range from 1.2(starting needle) to 0.7 (palesteel needle)
        var health = GetComponent<HealthManager>();
        health.initHp = 760;
        health.hp = 760;
    }

    /// <summary>
    /// Modify the damage of the boss.
    /// </summary>
    private void ModifyDamage()
    {
        foreach (var damageHero in GetComponentsInChildren<DamageHero>(true))
        {
            damageHero.damageDealt = 2;
        }

        //Make Phantom's pin throws deal two damage:
        var stateToPull = FsmUtil.GetState(_control, "G Pull Antic");
        if (stateToPull == null) { l.LogWarning("Pin for dmg not found!"); return; }
        foreach (var action in stateToPull.Actions)
        {
            if (action is DecelerateV2 decel)
            {
                GameObject Longpin = decel.gameObject.gameObject.value;
                Longpin.GetComponent<DamageHero>().damageDealt = 2;
            }
        }


    }

    /// <summary>
    /// Reduces time spent in the idle state.
    /// </summary>
    private void ShortenIdle()
    {
        foreach (var st in _control.FsmStates)
        {
            if (st.Name == "Idle")
            {
                foreach (var action in st.Actions)
                {
                    if (action is Wait wait)
                    {
                        wait.time = 0.55f; //Is 0.7 in the vanilla fight
                    }
                }
            }
        }
    }

    /// <summary>
    /// Allows Phantom to dash.
    /// </summary>
    private void CreateDash()
    {

        var fsm = _control.fsm;



        //Actions for Dash
        var tk = new Tk2dPlayAnimation
        {
            gameObject = new FsmOwnerDefault { OwnerOption = OwnerDefaultOption.UseOwner },
            animLibName = new FsmString(""),
            clipName = "Throw Dash",
        };

        var set = new SetVelocityByScale
        {
            gameObject = new FsmOwnerDefault { OwnerOption = OwnerDefaultOption.UseOwner },
            speed = -50f,
            ySpeed = 0f,
            everyFrame = false,
        };

        var wait = new Wait
        {
            time = 0.65f,
            finishEvent = FsmEvent.GetFsmEvent("FINISHED"),
        };

        var faceHero = new FaceObject
        {
            objectA = _control.gameObject,
            objectB = _heroTransform.gameObject,
            spriteFacesRight = false,
            playNewAnimation = false,
            resetFrame = false,
            everyFrame = false,
        };


        FsmState? GDash = FsmUtil.GetState(_control, "G Dash");
        ActivateGameObject activateDE = new ActivateGameObject();
        if (GDash != null)
        {
            foreach (var action in GDash.Actions)
            {
                if (action is ActivateGameObject y)
                {
                    activateDE = y;
                }
            }

        }

        FsmState? RangeCheckState = FsmUtil.GetState(_control, "Range Check");
        GetXDistance getXDistance = new GetXDistance();
        if (RangeCheckState != null)
        {
            foreach (var action in RangeCheckState.Actions)
            {
                if (action is GetXDistance xD)
                {
                    getXDistance = xD;
                    getXDistance.everyFrame = true;
                }
            }

        }

        var flComp = new FloatCompare
        {
            float1 = getXDistance.storeResult,
            float2 = 2.5f,
            tolerance = 0f,
            equal = FsmEvent.GetFsmEvent("FINISHED"),
            lessThan = FsmEvent.GetFsmEvent("FINISHED"),
            everyFrame = true,
        };





        //Create new states
        var ShortDash = new FsmState(_control.fsm);
        ShortDash.Name = "Short Dash";
        fsm.States = fsm.States.Append(ShortDash).ToArray();

        //Actions for Dash
        var flCompV2 = new FloatCompare
        {
            float1 = getXDistance.storeResult,
            float2 = 10.4f,
            tolerance = 0f,
            equal = FsmEvent.GetFsmEvent("FINISHED"),
            lessThan = FsmEvent.GetFsmEvent("FINISHED"),
            everyFrame = true,
        };

        ShortDash.Actions = new FsmStateAction[] { faceHero, tk, set, wait, activateDE, getXDistance, flCompV2 };

        FsmUtil.ChangeTransition(_control, "Far Range", "RUN TO", "Short Dash");


        //Air Dash State
        var DashAir = new FsmState(_control.fsm);
        DashAir.Name = "Short Air Dash";
        fsm.States = fsm.States.Append(DashAir).ToArray();

        Wait pause = new Wait
        {
            time = 0.2f,
            finishEvent = FsmEvent.GetFsmEvent("FINISHED"),
        };
        DashAir.Actions = new FsmStateAction[] { tk, set, pause, activateDE };


        //Create Upward Diagonal Dash
        var DashUp = new FsmState(_control.fsm);
        DashUp.Name = "Dash Diag";
        fsm.States = fsm.States.Append(DashUp).ToArray();

        //Actions for Dash
        var tkAir = new Tk2dPlayAnimation
        {
            gameObject = new FsmOwnerDefault { OwnerOption = OwnerDefaultOption.UseOwner },
            animLibName = new FsmString(""),
            clipName = "Air Throw Dash",
        };

        var waitDiagUp = new Wait
        {
            time = 0.15f,
            finishEvent = FsmEvent.GetFsmEvent("FINISHED"),
        };

        var PhanGO = new FsmOwnerDefault
        {
            gameObject = _control.gameObject,
            ownerOption = OwnerDefaultOption.SpecifyGameObject,
        };

        var VelAngLU = new SetVelocityAsAngle
        {
            gameObject = PhanGO,
            angle = 130f,
            speed = 40f,
        };

        var setgrav0 = new SetGravity2dScale
        {
            gameObject = PhanGO,
            gravityScale = 0f
        };

        DashUp.Actions = new FsmStateAction[] { tkAir, waitDiagUp, new InvokeMethod(FLUturn), activateDE, VelAngLU, setgrav0, /*setSideL*/ };


        var VelAngRU = new SetVelocityAsAngle
        {
            gameObject = PhanGO,
            angle = 50f,
            speed = 40f,
        };

        var VelAngRD = new SetVelocityAsAngle
        {
            gameObject = PhanGO,
            angle = 310f,
            speed = 40f,
        };

        var DashFRU = new FsmState(fsm);
        DashFRU.Name = "Dash Right Up";
        fsm.States = fsm.States.Append(DashFRU).ToArray();
        DashFRU.Actions = new FsmStateAction[] { tkAir, waitDiagUp, activateDE, new InvokeMethod(FRUturn), VelAngRU, setgrav0, /*setSideR*/ };

        var WhichWay = new FsmState(fsm);
        WhichWay.Name = "Which Way Down";
        fsm.States = fsm.States.Append(WhichWay).ToArray();

        var StolenAction = FsmUtil.GetAction<SendEventByScale>(_control, "Throw Lock", 3);
        if (StolenAction == null) { return; }
        WhichWay.Actions = new FsmStateAction[] { StolenAction };


        //Creates Downward Diagonal Dash

        var DashFRD = new FsmState(_control.fsm);
        DashFRD.Name = "Dash Right Down";
        fsm.States = fsm.States.Append(DashFRD).ToArray();
        DashFRD.Actions = new FsmStateAction[] { tkAir, activateDE, waitDiagUp, new InvokeMethod(FRDturn), VelAngRD, setgrav0 };




        var DashFLD = new FsmState(fsm);
        DashFLD.Name = "Dash Left Down";
        fsm.States = fsm.States.Append(DashFLD).ToArray();

        var VelAngLD = new SetVelocityAsAngle
        {
            gameObject = PhanGO,
            angle = 230f,
            speed = 40f,
        };
        DashFLD.Actions = new FsmStateAction[] { tkAir, activateDE, waitDiagUp, new InvokeMethod(FLDturn), VelAngLD, setgrav0 };


        // Checks the direction Phantom will dash in for sprite angling purposes.
        var DashFaces = new FsmState(fsm);
        DashFaces.Name = "Dash Faces";
        fsm.States = fsm.States.Append(DashFaces).ToArray();

        if (StolenAction == null) { return; }
        DashFaces.Actions = new FsmStateAction[] { StolenAction };

        FsmUtil.AddTransition(_control, "Short Dash", "FINISHED", "Dash Faces");
        FsmUtil.AddTransition(DashFaces, "L", "Dash Diag");
        FsmUtil.AddTransition(DashFaces, "R", "Dash Right Up");


        var Next = new FsmState(fsm);
        Next.Name = "After Up?";
        fsm.States = fsm.States.Append(Next).ToArray();


        var sendNext1 = new SendRandomEventV4
        {
            events = [FsmEvent.GetFsmEvent("PARRY"), FsmEvent.GetFsmEvent("A THROW"), FsmEvent.GetFsmEvent("EVADE")],
            weights = [.4f, .45f, 1f],
            eventMax = [2, 2, 4],
            missedMax = [5, 5, 5],
            activeBool = false
        };
        var sendNext2 = new SendRandomEventV4
        {
            events = [FsmEvent.GetFsmEvent("PARRY"), FsmEvent.GetFsmEvent("A THROW"), FsmEvent.GetFsmEvent("EVADE")],
            weights = [.5f, .8f, 1f],
            eventMax = [2, 2, 4],
            missedMax = [5, 5, 5],
            activeBool = false
        };

        Wait temp = new Wait() { time = 0.001f, finishEvent = FsmEvent.GetFsmEvent("FINISHED") };


        Next.Actions = new FsmStateAction[] { new InvokeMethod(resetTurn), sendNext1 };

        FsmUtil.AddTransition(Next, "PARRY", "Parry Antic");
        FsmUtil.AddTransition(Next, "A THROW", "Throw Lock");
        FsmUtil.AddTransition(Next, "EVADE", "Short Air Dash");

        var PostAir = new FsmState(fsm);
        PostAir.Name = "After Air Dash?";
        fsm.states = fsm.states.Append(PostAir).ToArray();
        PostAir.Actions = new FsmStateAction[] { sendNext2 };


        var PostDown = new FsmState(fsm);
        PostDown.Name = "After Down?";
        fsm.States = fsm.States.Append(PostDown).ToArray();
        PostDown.Actions = new FsmStateAction[] { new InvokeMethod(resetTurn), temp };


        FsmUtil.AddTransition(_control, "Dash Right Up", "FINISHED", "After Up?");
        FsmUtil.AddTransition(_control, "Dash Diag", "FINISHED", "After Up?");


        FsmUtil.AddTransition(DashAir, "FINISHED", "After Air Dash?");

        FsmUtil.AddTransition(PostAir, "PARRY", "Parry Antic");
        FsmUtil.AddTransition(PostAir, "A THROW", "Throw Lock");
        FsmUtil.AddTransition(PostAir, "EVADE", "Which Way Down");


        FsmUtil.AddTransition(WhichWay, "L", "Dash Left Down");
        FsmUtil.AddTransition(WhichWay, "R", "Dash Right Down");

        FsmUtil.AddTransition(DashFLD, "FINISHED", "After Down?");
        FsmUtil.AddTransition(DashFRD, "FINISHED", "After Down?");

        FsmUtil.AddTransition(PostDown, "FINISHED", "Stab Antic");

        //Enable gravity after full dash combo 
        var c = FsmUtil.GetState(_control, "Stab Antic");
        if (c == null) { return; }
        FsmUtil.InsertAction(c, new SetGravity2dScale { gameObject = PhanGO, gravityScale = 2.5f }, 1);


        //Remove contact damage during dash (Not originally planned, but as it turns out it needs to happen YESTERDAY)
        FsmUtil.AddAction(FsmUtil.GetState(_control, "Short Dash"), new InvokeMethod(ContactManager));
        FsmUtil.AddAction(FsmUtil.GetState(_control, "Throw Lock"), new InvokeMethod(ContactManager));
        FsmUtil.AddAction(FsmUtil.GetState(_control, "Parry Antic"), new InvokeMethod(ContactManager));
        FsmUtil.AddAction(FsmUtil.GetState(_control, "Stab Antic"), new InvokeMethod(ContactManager));

    }
    private void ContactManager()
    {
        var damageH = gameObject.GetComponent<DamageHero>();
        if (damageH == null) { l.LogWarning("DamageHero component not found!"); return; }
        var activeState = _control.ActiveStateName;
        if (activeState.Equals("Throw Lock") || activeState.Equals("Parry Antic") || activeState.Equals("Stab Antic"))
        {
            damageH.enabled = true;
        }
        else
        {
            damageH.enabled = false;
        }
    }

    /// <summary>
    /// Makes Phantom rotate in the direction of current dash. Naming scheme for ALL of the functions that handle this bc inefficiency: FL/R = facing left/right, U/L/R/D = up/left/down/right (direction).
    /// </summary>
    private void FLUturn()
    {
        _control.gameObject.transform.SetLocalPositionAndRotation(transform.localPosition, Quaternion.Euler(0, 0, 310));
    }
    private void FRUturn()
    {
        _control.gameObject.transform.SetLocalPositionAndRotation(transform.localPosition, Quaternion.Euler(0, 0, 50));
    }
    private void FLDturn()
    {
        _control.gameObject.transform.SetLocalPositionAndRotation(transform.localPosition, Quaternion.Euler(0, 0, 50));
    }
    private void FRDturn()
    {
        _control.gameObject.transform.SetLocalPositionAndRotation(transform.localPosition, Quaternion.Euler(0, 0, 310));
    }
    private void resetTurn()
    {
        _control.gameObject.transform.SetLocalPositionAndRotation(transform.localPosition, Quaternion.Euler(0, 0, 0));
    }

    /// <summary>
    /// Skips from beginning of the jump to Air Throw. This function also handles post throw/dash deceleration and follow-up choice.
    /// </summary>
    private void HopThrow()
    {
        var FallOrParry = new FsmState(_control.fsm);
        FallOrParry.Name = "After Throw Dash?";
        _control.fsm.States = _control.fsm.States.Append(FallOrParry).ToArray();

        var sendNext = new SendRandomEventV4
        {
            events = [FsmEvent.GetFsmEvent("PARRY"), FsmEvent.GetFsmEvent("FINISHED")],
            weights = [.95f, 1f],
            eventMax = [2, 3],
            missedMax = [3, 4],
            activeBool = false
        };
        FallOrParry.Actions = new FsmStateAction[] { sendNext };

        FsmState? jumpState = FsmUtil.GetState(_control, "Jump");
        if (jumpState != null) FsmUtil.ChangeTransition(jumpState, "FINISHED", "Throw Lock");
        FsmState? aFallState = FsmUtil.GetState(_control, "A Fall");
        if (aFallState != null) FsmUtil.ChangeTransition(aFallState, "FINISHED", "After Throw Dash?");
        FsmUtil.AddTransition(FallOrParry, "FINISHED", "In Air");
        FsmUtil.AddTransition(FallOrParry, "PARRY", "Parry Antic");

        FsmState? dragLState = FsmUtil.GetState(_control, "Dragoon Launch");
        FsmState? aimAState = FsmUtil.GetState(_control, "Throw Lock");
        foreach (var states in _control.FsmStates)
        {
            var r = FsmUtil.GetFirstActionOfType<SetRecoilSpeed>(states);

            if (aimAState != null && r != null && dragLState != null)
            {
                FsmUtil.InsertAction(_control, "Throw Lock", r, 0);

                foreach (var action in dragLState.Actions)
                {
                    if (action is SetRecoilSpeed setr)
                    {
                        setr.newRecoilSpeed = 0f;
                    }
                }
            }
        }

        var PhanGO = new FsmOwnerDefault
        {
            gameObject = _control.gameObject,
            ownerOption = OwnerDefaultOption.SpecifyGameObject,
        };

        var decel = new DecelerateXY
        {
            gameObject = PhanGO,
            decelerationX = 0.85f,
            decelerationY = 1f,
        };

        var AirDef = FsmUtil.GetState(_control, "In Air");
        if (AirDef == null) { return; }
        FsmUtil.InsertAction(AirDef, decel, 0);
    }

    /// <summary>
    /// Forces the boss to use Dragoon after a successful parry, and increases Dragoon speed on repeated parries.
    /// </summary>
    private void DragoonParry()
    {
        var PhantomStates = _control.FsmStates;
        var BlockState = _control.FsmStates.FirstOrDefault(state => state.Name == "Parry Block");
        HutongGames.PlayMaker.FsmEvent.SetEventIsGlobal("DRAGOON");  //Pretty sure this is unecessary
        var DragoonEvent = HutongGames.PlayMaker.FsmEvent.GetFsmEvent("DRAGOON");
        var BlockEvent = HutongGames.PlayMaker.FsmEvent.GetFsmEvent("BLOCKED HIT");


        FsmState? afterDeflect = null;
        FsmState? DragoonAntic = null;

        var dragDropParry = new FsmFloat("Parry Drop Set");
        dragDropParry.Value = 0.70f;
        _control.FsmVariables.FloatVariables = _control.FsmVariables.FloatVariables.Append(dragDropParry).ToArray();

        SetFsmFloat fl = new SetFsmFloat();
        fl.variableName = "Parry Drop Time";
        fl.setValue = dragDropParry;
        _control.AddAction("Parry Block", fl);



        foreach (var PhantomState in PhantomStates)
        {

            if (PhantomState.Name == "Parry Block")
            {
                afterDeflect = PhantomState;
                var parryActions = PhantomState.Actions.ToList();
                FsmUtil.AddAction(PhantomState, fl);
                parryActions.Insert(0, new SendEvent
                {
                    sendEvent = DragoonEvent

                });
                PhantomState.Actions = [.. parryActions];

            }
            if (PhantomState.Name == "Dragoon Antic")
            {
                DragoonAntic = PhantomState;

            }

            if (PhantomState.Name == "Drop Antic")
            {
                var dropAnt = PhantomState;
                var dropActions = dropAnt.Actions.ToList();

                dropActions.Insert(1, new FloatAdd
                {
                    floatVariable = dragDropParry,
                    add = -0.05f,

                });

                PhantomState.Actions = [.. dropActions];

                foreach (var action in dropAnt.Actions)
                {
                    if (action is Wait wait)
                    {
                        wait.time = dragDropParry;

                    }
                }

            }
            if (PhantomState.Name == "Dragoon End")
            {
                FsmUtil.AddAction(_control, "Dragoon End", (FsmStateAction)new SetInvincible
                {
                    target = new FsmOwnerDefault(),
                    Invincible = false,
                    InvincibleFromDirection = 0,
                    resetOnStateExit = false
                });
            }
        }
        if (afterDeflect != null && DragoonAntic != null)
        {

            afterDeflect.Transitions =
            [

                new FsmTransition
                        {
                           toFsmState = DragoonAntic,
                           toState = "Dragoon Antic",
                           FsmEvent = FsmEvent.Finished,
                        }];

        }

        //Y position for Phantom's ground height: 104.2494
        FsmState? posState = FsmUtil.GetState(_control, "Pos");
        if (posState != null)
        {
            foreach (var action in posState.Actions)
            {

                if (action is SetPosition2D setTD)
                {
                    setTD.Y = 104.2494f;
                    break;
                }


            }
        }

        //Lower limit for Dragoon (parry ver.) drop time, except i dont know if it works :0
        FsmState checkDropTime = new FsmState(_control.fsm);
        checkDropTime.Name = "Check Drop Time pleeease";
        _control.Fsm.States = _control.FsmStates.Append(checkDropTime).ToArray();

        var compTheThings = new FloatCompare
        {
            float1 = dragDropParry,
            float2 = 0.5f,
            tolerance = 0f,
            equal = FsmEvent.GetFsmEvent("NEXT"),
            lessThan = FsmEvent.GetFsmEvent("NEXT"),
            greaterThan = FsmEvent.GetFsmEvent("CANCEL")
        };
        checkDropTime.Actions = new FsmStateAction[] { compTheThings };

        FsmState changeDropTime = new FsmState(_control.fsm);
        changeDropTime.Name = "Change Drop Time";
        _control.Fsm.States = _control.FsmStates.Append(changeDropTime).ToArray();
        var changeTheThing = new SetFsmFloat
        {
            variableName = "Parry Drop Time",
            setValue = 0.51f,
        };

        changeDropTime.Actions = new FsmStateAction[] { changeTheThing, new Wait { time = 0.001f, finishEvent = FsmEvent.GetFsmEvent("FINISHED") } };

        var dropAnticState = FsmUtil.GetState(_control, "Drop Antic");
        if (posState == null) return;
        FsmUtil.ChangeTransition(posState, "FINISHED", "Check Drop Time pleeease");
        FsmUtil.AddTransition(checkDropTime, "NEXT", "Change Drop Time");
        FsmUtil.AddTransition(checkDropTime, "CANCEL", "Drop Antic");
        FsmUtil.AddTransition(changeDropTime, "FINISHED", "Drop Antic");

    }

    ///<summary>
    ///Adds a Cross Stitch after the second stab.
    ///</summary>
    private void StabStitch()
    {

        var ConsultTracker = new FsmState(_control.fsm);
        ConsultTracker.Name = "Consult Tracker";
        _control.fsm.States = _control.fsm.States.Append(ConsultTracker).ToArray();

        var PhanGO = new FsmOwnerDefault
        {
            gameObject = _control.gameObject,
            ownerOption = OwnerDefaultOption.SpecifyGameObject,
        };
        var HeroGO = new FsmOwnerDefault
        {
            gameObject = _hero,
            ownerOption = OwnerDefaultOption.SpecifyGameObject,
        };

        FsmBool ComboTracker = new FsmBool("Combo Tracker");
        SetBoolValue resetTracker = new SetBoolValue
        {
            boolVariable = ComboTracker,
            boolValue = false,
            everyFrame = false
        };
        SetBoolValue StabStitching = new SetBoolValue
        {
            boolVariable = ComboTracker,
            boolValue = true,
            everyFrame = false
        };

        BoolTest PickStab = new BoolTest
        {
            boolVariable = ComboTracker,
            isTrue = FsmEvent.GetFsmEvent("L"),
            isFalse = FsmEvent.GetFsmEvent("R"),
            everyFrame = false
        };

        ConsultTracker.Actions = new FsmStateAction[] { PickStab };
        FsmUtil.InsertAction(_control, "Range Check", resetTracker, 0);
        FsmUtil.InsertAction(_control, "Parry Swipe", StabStitching, 0);

        var ParryStab = new FsmState(_control.fsm);
        ParryStab.Name = "Parry Miss Stab";
        _control.fsm.States = _control.fsm.States.Append(ParryStab).ToArray();
        var activateGO = new ActivateGameObject();
        var audioClip = new AudioPlayerOneShotSingle();
        var decelXY = new DecelerateXY();
        var animEv = new Tk2dPlayAnimationWithEvents();
        var setParryStabVel = new SetVelocityByScale
        {
            gameObject = PhanGO,
            speed = -140f,
            ySpeed = 0f,
            everyFrame = false
        };


        FsmState? CState = FsmUtil.GetState(_control, "Counter Stance");


        if (CState != null)
        {
            foreach (var act in CState.Actions)
            {
                if (act is Wait wait)
                {
                    wait.time = 0.5f;
                }
            }
        }

        FsmState? FourthStabState = null;

        foreach (var state in _control.FsmStates)
        {
            if (state != null && state.Name == "Stab 4")
            {
                FourthStabState = state;
            }


            if (state != null && state.Name == "Stab 5")
            {
                foreach (var action in state.Actions)
                {
                    if (action is SetVelocityByScale setv) //for StabStitch finisher
                    {
                        setv.speed = -300f;
                    }



                    //The following actions are collected for use in the new "Parry Miss Stab" state
                    if (action is ActivateGameObject activate) { activateGO = activate; }
                    if (action is AudioPlayerOneShotSingle audio) { audioClip = audio; }
                    if (action is DecelerateXY decel) { decelXY = decel; }
                    if (action is Tk2dPlayAnimationWithEvents St5Anim) { animEv = St5Anim; }

                }
            }

            Tk2dPlayAnimationWithEvents StabMissAnim = new Tk2dPlayAnimationWithEvents
            {
                gameObject = PhanGO,
                clipName = "Stab 1",
                animationCompleteEvent = FsmEvent.GetFsmEvent("FINISHED")
            };

            ParryStab.Actions = new FsmStateAction[] { animEv, activateGO, audioClip, decelXY, setParryStabVel };
            FsmUtil.AddTransition(_control, "Parry Miss Stab", "FINISHED", "Stab 6");


            FsmUtil.ChangeTransition(_control, "Stab Check", "FINISHED", "Parry Swipe");
            FsmUtil.ChangeTransition(_control, "Fall?", "LAND", "Consult Tracker");
            FsmUtil.AddTransition(_control, "Consult Tracker", "R", "Parry Miss Stab");
            FsmUtil.AddTransition(_control, "Consult Tracker", "L", "Stab 5");


            if (state != null && state.Name == "Parry Stab")
            {
                foreach (var action in state.Actions)
                {
                    if (action is SetVelocityByScale setvbs)
                    {
                        setvbs.speed = -70f;
                    }
                }
            }


            FsmState? StabAnticState = FsmUtil.GetState(_control, "Stab Antic");
            FsmState? ParryEndState = FsmUtil.GetState(_control, "Parry End");

            if (StabAnticState != null)
            {
                foreach (var action in StabAnticState.Actions)
                {
                    if (action is FaceObjectV2 faceO)
                    {
                        ParryEndState?.InsertAction(faceO, 0);
                        var tempV = FsmUtil.GetFloatVariable(_control, "pauseBetweenTurns");
                        tempV = 0.1f;
                        if (ParryEndState != null)
                        {
                            FsmUtil.AddAction(ParryEndState, faceO);
                        }

                    }
                }
            }
        }
    }

    /// <summary>
    /// Make changes to the fsm when the boss enters phase 2. Smaller adjustments are handled in this function, and larger ones are called.
    /// </summary>
    private void ModifyPhase2()
    {

        MistDragoon();
        WraithSummoners();
        StitchStep();
        Backstep();

        //Adjust StabStitch finisher
        var StabFinisher = FsmUtil.GetState(_control, "Stab 5");
        if (StabFinisher != null)
        {
            foreach (var action in StabFinisher.Actions)
            {
                if (action is SetVelocityByScale setVelocityByScale)
                {
                    setVelocityByScale.speed = -200;
                }
            }
        }

        //Make G Throw combo into A Throw
        FsmUtil.ChangeTransition(FsmUtil.GetState(_control, "Catch Stab 3"), "FINISHED", "Set A Throw");

        //Remove Phase Two dragoon options
        FsmUtil.ChangeTransition(FsmUtil.GetState(_control, "Reselect 2"), "DRAGOON", "Backslide");
        foreach (var action in FsmUtil.GetState(_control, "Phase Move").Actions)
        {
            if (action is SendRandomEventV4 sendRandom)
            {
                sendRandom.events = new FsmEvent[] { FsmEvent.GetFsmEvent("PHASE"), FsmEvent.GetFsmEvent("A THROW") };
                sendRandom.weights = new FsmFloat[] { 0.5f, 0.3f };
                sendRandom.eventMax = new FsmInt[] { 2, 1 };
                sendRandom.missedMax = new FsmInt[] { 2, 3 };
            }
        }

        //Remove all parry options (Cutscene activation parry not included)
        FsmUtil.RemoveActionsOfType<SendRandomEventV4>(FsmUtil.GetState(_control, "After Throw Dash?"));
        FsmUtil.AddAction(_control, "After Throw Dash?", new NextFrameEvent { sendEvent = FsmEvent.GetFsmEvent("FINISHED") });
        FsmUtil.ChangeTransition(FsmUtil.GetState(_control, "After Up?"), "PARRY", "Short Air Dash");
        FsmUtil.ChangeTransition(FsmUtil.GetState(_control, "After Air Dash?"), "PARRY", "Which Way Down"); //This and the last line will mess up the weights in P2... fix that.

    }

    /// <summary>
    /// Remove the boss's ability to be stunned.
    /// </summary>
    private void RemoveStuns()
    {
        Destroy(gameObject.LocateMyFSM("Stun Control"));
    }

    /// <summary>
    /// Changes the Dragoon to spawn Wraiths and set the fog arena for Phase Two.
    /// </summary>
    private void MistDragoon()
    {
        var Owner = new FsmOwnerDefault
        {
            gameObject = _control.gameObject,
            ownerOption = OwnerDefaultOption.SpecifyGameObject,
        };


        FsmUtil.ChangeTransition(FsmUtil.GetState(_control, "Roar End"), "FINISHED", "Dragoon Antic");

        foreach (var action in FsmUtil.GetState(_control, "Pos").Actions)
        {
            if (action is SetPosition2D s)
            {
                s.X = 84.5f;
                s.Y = 104.2494f;
            }
        }
        foreach (var action in FsmUtil.GetState(_control, "Drop Antic").Actions)
        {
            if (action is Wait w)
            {
                w.time = 1f;
            }
        }

        var Spawn = new FsmState(_control.fsm);
        Spawn.Name = "Mist Dragoon Spawn State";
        FsmUtil.AddState(_control, Spawn);
        FsmUtil.ChangeTransition(FsmUtil.GetState(_control, "Pos"), "FINISHED", "Set Arena");
        FsmUtil.ChangeTransition(FsmUtil.GetState(_control, "Set Arena"), "FINISHED", "Mist Dragoon Spawn State");
        Spawn.Actions = new FsmStateAction[] { new InvokeCoroutine(AddDragoonWraiths, false), new Wait { time = 1, finishEvent = FsmEvent.GetFsmEvent("FINISHED") } };


        FsmUtil.AddTransition(Spawn, "FINISHED", "Drop Antic");
        FsmUtil.ChangeTransition(FsmUtil.GetState(_control, "Dragoon Blast"), "FINISHED", "Dragoon End");

        _control.AddAction("Set Arena", new InvokeMethod(LightOff));
    }

    private IEnumerator AddDragoonWraiths()
    {

        var WraithPrefab = spawnedWraith;
        if (WraithPrefab == null)
        {
            l.LogWarning("Wraith Prefab was not located successfully!");
            yield break;
        }

        WraithPrefab.transform.position = Vector3.zero;

        var One = Instantiate(WraithPrefab.transform.gameObject, transform);
        var Two = Instantiate(WraithPrefab.transform.gameObject, transform);
        var Three = Instantiate(WraithPrefab.transform.gameObject, transform);
        var Four = Instantiate(WraithPrefab.transform.gameObject, transform);


        One.gameObject.SetActive(false);
        Two.gameObject.SetActive(false);
        Three.gameObject.SetActive(false);
        Four.gameObject.SetActive(false);



        yield return new SpawnObjectFromGlobalPoolDelay
        {
            gameObject = One,
            spawnPoint = _control.gameObject,
            position = new FsmVector3 { Value = new Vector3(0, 0, 0) },
            storeObject = One,
            delayMin = 0.4f,
            delayMax = 0.8f
        }; //next three lines are identical except for objects. Delay is turned off at the moment.
        yield return new SpawnObjectFromGlobalPoolDelay { gameObject = Two, spawnPoint = _control.gameObject, storeObject = Two, delayMin = 0.4f, delayMax = 0.8f };
        yield return new SpawnObjectFromGlobalPoolDelay { gameObject = Three, spawnPoint = _control.gameObject, storeObject = Three, delayMin = 0.4f, delayMax = 0.8f };
        yield return new SpawnObjectFromGlobalPoolDelay { gameObject = Four, spawnPoint = _control.gameObject, storeObject = Four, delayMin = 0.4f, delayMax = 0.8f };

        One.transform.position = new Vector3(76.1666f, One.transform.position.y + 20, 0.0064f);
        Two.transform.position = new Vector3(80.3333f, One.transform.position.y, One.transform.position.z);
        Three.transform.position = new Vector3(88.6667f, One.transform.position.y, One.transform.position.z);
        Four.transform.position = new Vector3(92.8334f, One.transform.position.y, One.transform.position.z);

        One.gameObject.SetActive(true);
        Two.gameObject.SetActive(true);
        Three.gameObject.SetActive(true);
        Four.gameObject.SetActive(true);


    }

    /// <summary>
    /// Turn off the light in the upper right corners of the room.
    /// </summary>
    private void LightOff()
    {
        var lamp = GameObject.Find("WP_lamp0003 (5)");
        if (lamp != null)
        {
            foreach (Transform child in lamp.transform)
            {
                child.gameObject.SetActive(false);
            }
        }
        var abyssLamp = GameObject.Find("WP_lamp0003(5)");
        if (abyssLamp != null)
        {
            foreach (Transform child in abyssLamp.transform)
            {
                child.gameObject.SetActive(false);
            }
        }
    }
    /// <summary>
    /// Summons Wraiths on normal Phase 2 Dash movements. Wraiths can sometimes die on spawn if close to a surface; this is accidental. May or may not fix.
    /// </summary>
    private void WraithSummoners()
    {
        var GDash = FsmUtil.GetState(_control, "G Dash");
        if (GDash == null) { return; }
        FsmUtil.AddAction(GDash, new InvokeCoroutine(AddWraith, false));
        var ADash = FsmUtil.GetState(_control, "A Dash");
        if (ADash == null) { return; }
        FsmUtil.AddAction(ADash, new InvokeCoroutine(AddWraith, false));
        var SDash = FsmUtil.GetState(_control, "Short Dash");
        if (SDash == null) { return; }
        FsmUtil.AddAction(SDash, new InvokeCoroutine(AddWraith, true));
        var ASDash = FsmUtil.GetState(_control, "Short Air Dash");
        if (ASDash == null) { return; }
        FsmUtil.AddAction(ASDash, new InvokeCoroutine(AddWraith, false));
        var RDDash = FsmUtil.GetState(_control, "Dash Right Down");
        if (RDDash == null) { return; }
        FsmUtil.AddAction(RDDash, new InvokeCoroutine(AddWraith, false));
        var LDDash = FsmUtil.GetState(_control, "Dash Left Down");
        if (LDDash == null) { return; }
        FsmUtil.AddAction(LDDash, new InvokeCoroutine(AddWraith, false));
    }

    private IEnumerator AddWraith()
    {
        var WraithPrefab = spawnedWraith;
        if (WraithPrefab == null)
        {
            l.LogWarning("Wraith Prefab was not located successfully!");
            yield break;
        }

        WraithPrefab.transform.position = Vector3.zero;

        var WraithClone = Instantiate(WraithPrefab.transform.gameObject, transform);

        yield return new SpawnObjectFromGlobalPoolV2
        {
            gameObject = WraithClone,
            spawnPoint = _control.gameObject,
        };
        WraithClone.SetActive(true);
    }

    /// <summary>
    /// Replaces Phantom's Run Away behaviour with a grounded teleport movement.
    /// </summary>
    private void Backstep() //can likely combine with stitchstep, just be careful
    {
        FsmOwnerDefault Owner = new FsmOwnerDefault
        {
            gameObject = _control.gameObject,
            ownerOption = OwnerDefaultOption.UseOwner
        };


        var BackAntic = new FsmState(_control.fsm);
        BackAntic.Name = "Backstep Antic";

        SetVelocity Stop = new SetVelocity
        {
            gameObject = Owner,
            x = 0,
            y = 0,
            z = 0
        };

        BackAntic.Actions = new FsmStateAction[] { Stop };
        FsmUtil.AddState(_control, BackAntic);

        var a = FsmUtil.GetState(_control, "Phase Antic");
        if (a == null) { l.LogWarning("Phase Antic not found!"); return; }
        foreach (var action in a.Actions)
        {
            FsmUtil.AddAction(BackAntic, action);
        }


        var BackSlide = new FsmState(_control.fsm);
        BackSlide.Name = "Backslide";

        SetMeshRenderer Vanish = new SetMeshRenderer
        {
            gameObject = Owner,
            active = false
        };
        Wait Wait = new Wait
        {
            time = 0.2f,
            finishEvent = FsmEvent.GetFsmEvent("FINISHED")
        };
        SetVelocityByScale Reverse = new SetVelocityByScale
        {
            gameObject = Owner,
            speed = -35,
            ySpeed = 0
        };


        BackSlide.Actions = new FsmStateAction[] { Vanish, Reverse, Wait };
        FsmUtil.AddState(_control, BackSlide);


        var BackEnd = new FsmState(_control.fsm);
        BackEnd.Name = "Backstep End";


        BackEnd.Actions = new FsmStateAction[] { Stop };
        foreach (var action in FsmUtil.GetState(_control, "Phase In").Actions)
        {
            FsmUtil.AddAction(BackEnd, action);
        }
        foreach (var action in FsmUtil.GetState(_control, "Fog In").Actions)
        {
            if (action is PlayParticleEmitter)
            {
                FsmUtil.AddAction(BackEnd, action);
            }
        }
        FsmUtil.AddState(_control, BackEnd);

        FsmUtil.AddTransition(BackAntic, "FINISHED", "Backslide");
        FsmUtil.AddTransition(BackSlide, "FINISHED", "Backstep End");


        var DashOrFar = new FsmState(_control.fsm);
        DashOrFar.Name = "After Backstep?";
        var AfterPick = new SendRandomEventV4
        {
            events = [FsmEvent.GetFsmEvent("FAR RANGE"), FsmEvent.GetFsmEvent("RUN TO")],
            weights = [1f, 0.4f],
            eventMax = [3, 5],
            missedMax = [3, 2],
            activeBool = false
        };
        DashOrFar.Actions = new FsmStateAction[] { AfterPick };
        FsmUtil.AddState(_control, DashOrFar);
        FsmUtil.AddTransition(BackEnd, "FINISHED", "After Backstep?");

        FsmUtil.AddTransition(DashOrFar, "FAR RANGE", "Far Range");
        FsmUtil.AddTransition(DashOrFar, "RUN TO", "Short Dash");



        //Change weights to add backstep
        var closeRange = FsmUtil.GetState(_control, "Close Range");
        var ClosePicker = new SendRandomEventV4
        {
            events = [FsmEvent.GetFsmEvent("STAB COMBO"), FsmEvent.GetFsmEvent("EVADE"), FsmEvent.GetFsmEvent("G THROW")],
            weights = [1f, 1f, 0.85f],
            eventMax = [3, 1, 2],
            missedMax = [3, 3, 4],
            activeBool = false
        };
        closeRange.Actions = new FsmStateAction[] { ClosePicker };
        FsmUtil.AddTransition(closeRange, "STAB COMBO", "Stab Antic"); //is this redundant bc the transition already existed?
        FsmUtil.ChangeTransition(closeRange, "EVADE", "Backstep Antic");
        FsmUtil.AddTransition(closeRange, "G THROW", "G Throw Antic");

    }

    /// <summary>
    /// Replaces Phantom's stab cancel (into evade) with a mist backstep before continuing StabStitch combo.
    /// </summary>
    private void StitchStep()
    {
        FsmOwnerDefault Owner = new FsmOwnerDefault
        {
            gameObject = _control.gameObject,
            ownerOption = OwnerDefaultOption.UseOwner
        };

        var StepAntic = new FsmState(_control.fsm);
        StepAntic.Name = "Stitchstep Antic";

        SetVelocity Stop = new SetVelocity
        {
            gameObject = Owner,
            x = 0,
            y = 0,
            z = 0
        };

        StepAntic.Actions = new FsmStateAction[] { Stop };
        FsmUtil.AddState(_control, StepAntic);

        var a = FsmUtil.GetState(_control, "Phase Antic");
        if (a == null) { l.LogWarning("Phase Antic not found!"); return; }
        foreach (var action in a.Actions)
        {
            FsmUtil.AddAction(StepAntic, action);
        }


        var TeleSlide = new FsmState(_control.fsm);
        TeleSlide.Name = "Teleport Stitch Slide";

        SetMeshRenderer Vanish = new SetMeshRenderer
        {
            gameObject = Owner,
            active = false
        };
        Wait Wait = new Wait
        {
            time = 0.2f,
            finishEvent = FsmEvent.GetFsmEvent("FINISHED")
        };
        SetVelocityByScale Reverse = new SetVelocityByScale
        {
            gameObject = Owner,
            speed = -85,
            ySpeed = 0
        };


        TeleSlide.Actions = new FsmStateAction[] { Vanish, Reverse, Wait };
        FsmUtil.AddState(_control, TeleSlide);


        var TeleEnd = new FsmState(_control.fsm);
        TeleEnd.Name = "Stitch Step End";


        TeleEnd.Actions = new FsmStateAction[] { Stop };
        foreach (var action in FsmUtil.GetState(_control, "Phase In").Actions)
        {
            FsmUtil.AddAction(TeleEnd, action);
        }
        foreach (var action in FsmUtil.GetState(_control, "Fog In").Actions)
        {
            if (action is PlayParticleEmitter)
            {
                FsmUtil.AddAction(TeleEnd, action);
            }
        }
        FsmUtil.AddState(_control, TeleEnd);

        FsmUtil.ChangeTransition(FsmUtil.GetState(_control, "Stab Check"), "EVADE", "Stitchstep Antic");
        FsmUtil.AddTransition(StepAntic, "FINISHED", "Teleport Stitch Slide");
        FsmUtil.AddTransition(TeleSlide, "FINISHED", "Stitch Step End");
        FsmUtil.AddTransition(TeleEnd, "FINISHED", "Parry Swipe");
    }

    /// <summary>
    /// Handles the cutscene that leads into P3.
    /// </summary>
    private void PrepFleetingPhantom()
    {
        //for later:
        var DCPhantom = GameObject.Find("Boss Scene").transform.GetChild(18).GetChild(3);
        if (DCPhantom == null) { l.LogWarning("DC Phantom (for cutscene) not found!"); return; }


        CheckTargetDirection dPick = (CheckTargetDirection)_control.GetState("Hornet Position").Actions[8];
        dPick.leftEvent = FsmEvent.GetFsmEvent("R");

        SetFloatValue heroOffset = (SetFloatValue)_control.GetState("Hornet R").Actions[4];
        heroOffset.floatValue = 0; //CHANGE THIS TO LINE UP WHEN WE HAVE SPRITES
        AnimatePositionTo toDelete = (AnimatePositionTo)_control.GetState("Kickback").Actions[8];
        FsmOwnerDefault scenePhan = toDelete.gameObject;
        toDelete.toValue = new FsmVector3 { value = new Vector3(82.25f, 104.2494f) };

        _control.AddAction("DC Prepare", new FlipScale
        {
            gameObject = scenePhan,
            flipHorizontally = true,
            lateUpdate = false
        });
        Tk2dPlayAnimation PrepPh = (Tk2dPlayAnimation)_control.GetState("DC Prepare").Actions[0];
        PrepPh.clipName = "Parry Antic";

        Tk2dPlayAnimation DashPh = (Tk2dPlayAnimation)_control.GetState("DC Dash").Actions[1];
        DashPh.clipName = "Parry Stance";
        _control.GetState("DC Dash").Actions[6].enabled = false;

        var toGame = FsmUtil.GetState(_control, "Fail Hit");
        FsmUtil.AddAction(toGame, new InvokeMethod(AddP3Health));
        _control.GetState("Time Freeze").Actions[6].enabled = false;
        _control.AddAction("Time Freeze", new InvokeMethod(ChangeTextures));
        _control.AddAction("Time Freeze", new InvokeMethod(EndExtra));



        FsmState hPrep = new FsmState(_control.fsm);
        hPrep.Name = "Clash Spark Antic";
        _control.AddState(hPrep);
        hPrep.Actions = new FsmStateAction[] { new InvokeMethod(HornetDCManager), new NextFrameEvent { sendEvent = FsmEvent.GetFsmEvent("FINISHED") } };
        _control.ChangeTransition("DC Dash", "FINISHED", "Clash Spark Antic");
        _control.AddTransition("Clash Spark Antic", "FINISHED", "Time Freeze");

        FsmState Striker = new FsmState(_control.fsm);
        Striker.Name = "Clash Spark";
        _control.AddState(Striker);
        FsmUtil.ChangeTransition(_control, "Time Freeze", "FINISHED", "Clash Spark");

        Striker.Actions = new FsmStateAction[] { new InvokeMethod(SparkScene), new Wait { time = 1.05f, finishEvent = FsmEvent.GetFsmEvent("FINISHED") } };

        FsmState Knockback = new FsmState(_control.fsm);
        Knockback.Name = "Kickback 2";
        _control.AddState(Knockback);
        FsmUtil.AddTransition(_control, "Clash Spark", "FINISHED", "Fail Hit");
        FsmUtil.ChangeTransition(_control, "Fail Hit", "FINISHED", "Kickback 2");

        //Clips to try for hero knockback: Stun, Idle Hurt, Weakened Stun, Weak Walk, Weak Walk To Idle


        Knockback.Actions = new FsmStateAction[] { _control.GetState("Cross Slash End").Actions[2],  new InvokeMethod(CutsceneExplosion), new InvokeMethod(StunAnimManager),
             new Tk2dPlayAnimation
             {
                gameObject = new FsmOwnerDefault{gameObject = DCPhantom.gameObject, ownerOption = OwnerDefaultOption.SpecifyGameObject},
                animLibName = "",
                clipName = "Stun Recover"
             },
             new Tk2dPlayAnimation
             {
                 gameObject = new FsmOwnerDefault{ gameObject = _hero, ownerOption = OwnerDefaultOption.SpecifyGameObject},
                 animLibName = "",
                 clipName = "Idle Hurt"
             },
             _control.GetState("Stun Start").Actions[1],
        new Wait { time = 2.15f*1.65f, finishEvent = FsmEvent.GetFsmEvent("FINISHED") }};

        _control.AddTransition("Kickback 2", "FINISHED", "Dragoon Roar");
        var P3Start = FsmUtil.GetState(_control, "Dragoon Roar");
        P3Start.GetAction<Wait>(3).time = 1.5f;
        _control.AddAction("Dragoon Roar", new InvokeMethod(StunAnimManager));

        FsmUtil.AddAction(_control.GetState("Final Parry"), _control.GetState("Hornet Parry").Actions[0]); //Stop music
        FsmUtil.AddAction(_control.GetState("Final Parry"), new InvokeMethod(ModifyPhase3)); //Prepare FSM for Phase 3 (Fleeting Phantom)
        _control.AddAction("Dragoon Roar", GameObject.Find("Boss Scene").LocateMyFSM("Control").GetState("Organ Note").Actions[4]); //Restart music


        FsmState StartIdle = new FsmState(_control.fsm);
        StartIdle.Name = "P3 Idle Start";
        _control.AddState(StartIdle);
        StartIdle.Actions = new FsmStateAction[] {
        new Tk2dPlayAnimation{ gameObject = new FsmOwnerDefault{ownerOption = OwnerDefaultOption.UseOwner}, animLibName = "", clipName = "Idle"},
        new Wait{ time = 1.45f, finishEvent = FsmEvent.GetFsmEvent("FINISHED")}
        };
        FsmUtil.ChangeTransition(P3Start, "FINISHED", "P3 Idle Start");
        _control.AddTransition("P3 Idle Start", "FINISHED", "G Throw Antic");

        Tk2dPlayAnimation roar = new Tk2dPlayAnimation
        {
            gameObject = new FsmOwnerDefault { ownerOption = OwnerDefaultOption.UseOwner },
            animLibName = "",
            clipName = "Rage Roar"
        };
        SetMeshRenderer show = new SetMeshRenderer
        {
            gameObject = new FsmOwnerDefault { ownerOption = OwnerDefaultOption.UseOwner },
            active = true,
        };
        SetInvincible stopInv = new SetInvincible
        {
            target = new FsmOwnerDefault { ownerOption = OwnerDefaultOption.UseOwner },
            Invincible = false,
            InvincibleFromDirection = 0,
            resetOnStateExit = false,
        };
        FsmStateAction[] forRoar = new FsmStateAction[] { roar, show, stopInv };
        FsmUtil.AddActions(P3Start, forRoar);

        FsmUtil.AddAction(_control, "Final Parry", new InvokeMethod(WraithCutsceneCheck));
        foreach (var action in P3Start.Actions)
        {
            if (action is StartRoarEmitter yell)
            {
                yell.delay = 0.25f;
                yell.stunHero = true;
            }
            if (action is Wait wait)
            {
                wait.time = 2.25f;
            }
            if (action is SetRecoilBlocked recoilBlocked)
            {
                recoilBlocked.IsUpBlocked = false; //yes i was having problems with fsmutil.removeaction why do you ask  (probably my fault tbh)
                recoilBlocked.IsLeftBlocked = false;
                recoilBlocked.IsDownBlocked = false;
                recoilBlocked.IsRightBlocked = false;
            }
        }

        //Prevent the Radiance from appearing on cutscene activation:
        var TheWhite = GameObject.Find("Boss Scene").transform.GetChild(18).GetChild(6).GetChild(0).gameObject;
        TheWhite.SetActive(false);
    }

    /// <summary>
    /// Destroy any Wraiths present during the cutscene. Could be added to the state which displays the clash cutscene for smoother visuals, but that would result in a small chance of unfair damage being administered.
    /// </summary>
    private void WraithCutsceneCheck()
    {
        var Wraiths = GameObject.FindGameObjectsWithTag("Wraith");
        if (Wraiths != null)
        {
            foreach (var w in Wraiths)
            {
                Destroy(w);
            }
            return;
        }
        return;
    }

    private void SparkScene()
    {
        var flint = Instantiate<GameObject>(spawnedFlint);
        for (int c = 0; c <= 2; c++)
        {
            var fPart = flint.transform.GetChild(c);
            fPart.gameObject.transform.position = new Vector3(84f, 104.654f);
            fPart.gameObject.SetActive(false);
            fPart.gameObject.SetActive(true);
        }
    }

    private void HornetDCManager()
    {

        var hornetextra = GameObject.Find("Boss Scene").transform.GetChild(18).GetChild(2).gameObject; //PosB is child 2, PosC is child 7 iirc
        var hornet = GameObject.Find("Boss Scene").transform.GetChild(18).GetChild(7).gameObject;
        
        hornet.SetActive(false);
        hornet.transform.localScale = new Vector3(1.2f, 1.2f, 1);
        hornet.transform.SetPositionY(105);
        hornet.transform.SetPositionX(84.3387f);
        hornet.SetActive(true);

    }
    /// <summary>
    /// Get rid of the extra DC Hornet.
    /// </summary>
    private void EndExtra()
    {
        Translate dcT = (Translate)_control.GetState("Time Freeze").Actions[7];
        GameObject go = dcT.gameObject.gameObject.value;
        Destroy(go.GetComponent<tk2dSpriteAnimator>());
        Destroy(go.GetComponent<tk2dSprite>());

        
    }
    private void CutsceneExplosion()
    {
        var BombPrefab = spawnedExplosion;
        var ExplosionClone = Instantiate(BombPrefab.transform.gameObject, transform);
        Destroy(ExplosionClone.GetComponentInChildren<DamageEnemies>());

        ExplosionClone.transform.position = gameObject.transform.position;
        ExplosionClone.transform.SetPositionX(transform.position.x + 1.5f);
        ExplosionClone.transform.SetPositionZ(2);
        ExplosionClone.transform.SetScale2D(new Vector2(2.75f, 2.75f));
        ExplosionClone.GetComponent<Animator>().enabled = true;
        ExplosionClone.GetComponent<AutoRecycleSelf>().enabled = true;
        ExplosionClone.GetComponent<AudioSource>().enabled = true;


        //Change properties of the Phantom Light GameObject:
        var light = _control.gameObject.transform.GetChild(26).gameObject;
        light.GetComponent<SpriteRenderer>().color = new Color(1, 0.51f, 0, 0.578f);


        //End Flint and DC Hornet effects:
        var fToEnd = GameObject.Find("Cutscene Flint(Clone)");
        if (fToEnd != null) { fToEnd.SetActive(false); }
        GameObject? hornet = null;
        var DCS = GameObject.Find("Boss Scene").transform.GetChild(18);
        foreach (Transform dc in DCS)
        {
            if(dc.gameObject.name.Equals("DC Hornet PosC"))
            {
                hornet = dc.gameObject;
            }
        }

        if (hornet != null)
        {
            Destroy(hornet);
        }
        

    }


    private void StunAnimManager()
    {
        var DCPhantom = GameObject.Find("Boss Scene").transform.GetChild(18).GetChild(3);
        if (DCPhantom == null) { l.LogWarning("DC Phantom (for cutscene) not found!"); return; }
        if (_control.ActiveStateName.Equals("Dragoon Roar")) { DCPhantom.gameObject.SetActive(false); return; }
        DCPhantom.gameObject.SetActive(true);

        var recover = DCPhantom.GetComponent<tk2dSpriteAnimator>().library.GetClipByName("Stun Recover");
        var land = DCPhantom.GetComponent<tk2dSpriteAnimator>().library.GetClipByName("Stun Land");

       

        recover.fps = 7.18f;
        recover.wrapMode = tk2dSpriteAnimationClip.WrapMode.PingPong;

        recover.frames[3] = recover.frames[1];
        recover.frames[0] = land.frames[1];
        recover.frames[1] = land.frames[2];
        recover.frames[2] = land.frames[0];

    }

    /// <summary>
    /// Removes Phase Two Wraith spawns and restores transitions that were altered for Phase Two.
    /// </summary>
    private void UndoWraiths()
    {
        //Remove Wraiths:
        FsmUtil.RemoveActionsOfType<InvokeCoroutine>(_control);

        //Remove G to A throw transition
        FsmUtil.ChangeTransition(FsmUtil.GetState(_control, "Catch Stab 3"), "FINISHED", "To Idle");

    }
   
    private void ModifyPhase3()
    {
        Harmony _harmony = new Harmony("ThreadspunWraithPhantomOverhaul");
        _harmony.PatchAll(typeof(P3Patch));
        var BSCTRL = GameObject.Find("Boss Scene").LocateMyFSM("Control");
        _control.AddAction("Dragoon Roar", BSCTRL.GetState("Start Battle").Actions[3]);
        _control.AddAction("Dragoon Roar", new InvokeMethod(DarkenFog));
        _control.AddAction("Dragoon Roar", new InvokeMethod(PrepDeath));

        UndoWraiths();
        SaveDragoonAnim();
        PierceStitch();
        FlameThrow();
        FlameDragoon();
        ComboDragoon();
        SThrow();
        ApplyPinExplosion();


        //Brighten the room (turn top right corner lamp back on):
        var lamp = GameObject.Find("WP_lamp0003 (5)");
        if (lamp != null)
        {
            foreach (Transform child in lamp.transform)
            {
                child.gameObject.SetActive(true);
            }
        }
        var abyssLamp = GameObject.Find("WP_lamp0003(5)");
        if (abyssLamp != null)
        {
            foreach (Transform child in abyssLamp.transform)
            {
                child.gameObject.SetActive(true);
            }
        }


        //Alter Air Throw attack:
        var aW = (Wait)_control.GetState("A Throw").Actions[11];
        aW.time = 0.325f; //normally 0.2
        var pW = (Wait)_control.GetState("A Pull Wait").Actions[1];
        pW.time = 0.175f; //normally 0.35

    }

    private void AddP3Health()
    {
        var health = GetComponent<HealthManager>();
        health.hp = 440;
    }


    private tk2dSpriteAnimationFrame[]? vanillaDragoon;
    private void SaveDragoonAnim()
    {
        var antAnim = gameObject.GetComponent<tk2dSpriteAnimator>().library.GetClipByName("Dragoon Antic");
        tk2dSpriteAnimationFrame[] AnimSaved = antAnim.frames;
        vanillaDragoon = AnimSaved;

    }

    private void PierceStitch()
    {
        var Owner = new FsmOwnerDefault
        {
            gameObject = _control.gameObject,
            ownerOption = OwnerDefaultOption.SpecifyGameObject,
        };

        FsmUtil.ChangeTransition(FsmUtil.GetState(_control, "Stab Check"), "EVADE", "Parry Swipe");
        FsmUtil.AddAction(FsmUtil.GetState(_control, "Stab 5"), new InvokeMethod(fixAntic));
        FsmUtil.AddAction(FsmUtil.GetState(_control, "Stab 5"), new Wait { time = 0.30f, finishEvent = FsmEvent.GetFsmEvent("FINISHED") });
        FsmUtil.AddAction(FsmUtil.GetState(_control, "Stab 5"), new InvokeCoroutine(PierceBomb, true));

        DecelerateXY? DecelXY = null;
        int index = 0;
        foreach (var action in FsmUtil.GetState(_control, "Stab 5").Actions)
        {
            if (action is Tk2dPlayAnimationWithEvents anim)
            {
                anim.clipName = "Stab 1";
                anim.animationCompleteEvent = FsmEvent.GetFsmEvent("CANCEL"); //should do nothing
            }
            if (action is SetVelocityByScale setVelocity)
            {
                setVelocity.speed = -80;
            }
            if (action is DecelerateXY slow)
            {
                DecelXY = slow;
                FsmUtil.RemoveAction(_control, "Stab 5", index);
            }
            index += 1;
        }
        index = 0;

        foreach (var action in FsmUtil.GetState(_control, "Parry Swipe").Actions)
        {
            if (action is SetVelocityByScale setVelocity)
            {
                setVelocity.speed = -40;
            }
        }


        FsmState toFive = new FsmState(_control.fsm);
        toFive.Name = "To Stab 5";
        FsmUtil.AddState(_control, toFive);

        Tk2dPlayAnimationWithEvents WindUp = new Tk2dPlayAnimationWithEvents
        {
            gameObject = Owner,
            clipName = "Stab Antic",
            animationCompleteEvent = FsmEvent.GetFsmEvent("FINISHED")
        };

        foreach (var action in FsmUtil.GetState(_control, "StabToEvade").Actions)
        {
            if (action is FaceObject face)
            {
                FsmUtil.AddAction(FsmUtil.GetState(_control, "To Stab 5"), action);
            }

        }
        toFive.Actions = new FsmStateAction[] { WindUp, new InvokeMethod(slowAntic) };

        FsmUtil.ChangeTransition(_control, "Fall?", "LAND", "To Stab 5");
        FsmUtil.AddTransition(toFive, "FINISHED", "Consult Tracker");


        FsmState FiveHold = new FsmState(_control.fsm);
        FiveHold.Name = "Stab 5 Delay";
        FsmUtil.AddState(_control, FiveHold);
        if (DecelXY == null) { l.LogWarning("DecelerateXY not found!"); return; }
        FiveHold.Actions = new FsmStateAction[] { DecelXY, new Wait { time = 0.30f, finishEvent = FsmEvent.GetFsmEvent("FINISHED") } };

        FsmUtil.ChangeTransition(FsmUtil.GetState(_control, "Stab 5"), "FINISHED", "Stab 5 Delay");
        FsmUtil.AddTransition(FiveHold, "FINISHED", "Stab 6");


        //Stab 5 visual effects/camera shake

        foreach (var action in FsmUtil.GetState(_control, "Dragoon Antic").Actions)
        {
            if (action is DoCameraShake cam)
            {
                FsmUtil.AddAction(FsmUtil.GetState(_control, "Stab 5"), cam);
            }
        }

        GameObject? steam = null;
        var particles = spawnedBomb.GetComponentsInChildren<ParticleSystem>();
        foreach (var sys in particles)
        {
            if (sys.gameObject.name.Equals("Pt Charge Steam"))
            {
                steam = sys.gameObject;
            }
        }
        if (steam == null) { l.LogWarning("Steam not found!"); return; }
        PlayParticleEmitterInState SteamTrail = new PlayParticleEmitterInState
        {
            gameObject = new FsmOwnerDefault { gameObject = steam, ownerOption = OwnerDefaultOption.SpecifyGameObject, }
        };
        FsmUtil.AddAction(FsmUtil.GetState(_control, "Stab 5"), SteamTrail);

        FsmUtil.AddAction(FsmUtil.GetState(_control, "Stab 5"), new InvokeCoroutine(GrindFetcher, false));
        FsmUtil.AddAction(FsmUtil.GetState(_control, "Stab 6"), new InvokeMethod(killGrind));


    }

    private void slowAntic()
    {
        _control.gameObject.GetComponent<tk2dSpriteAnimator>().library.GetClipByName("Stab Antic").fps = 70;
    }
    private void fixAntic()
    {
        _control.gameObject.GetComponent<tk2dSpriteAnimator>().library.GetClipByName("Stab Antic").fps = 12;
    }

    private IEnumerator GrindFetcher()
    {
        var GrindPrefab = spawnedGrind;
        if (GrindPrefab == null)
        {
            l.LogWarning("Grind Prefab was not located successfully!");
            yield break;
        }

        GrindPrefab.transform.position = Vector3.zero;

        var Grind = Instantiate(GrindPrefab.transform.gameObject, transform);
        Grind.SetActive(false);

        yield return new ActivateGameObject
        {
            gameObject = new FsmOwnerDefault { gameObject = Grind, ownerOption = OwnerDefaultOption.SpecifyGameObject },
            activate = true,
            recursive = false,
            resetOnExit = true,
            everyFrame = false
        };
        yield return new SpawnObjectFromGlobalPoolV2
        {
            gameObject = Grind,
            spawnPoint = _control.gameObject,
            storeObject = Grind,
        };

        var PTP = _control.gameObject.transform.position;
        Grind.transform.position = new Vector3(PTP.x - 0.75f, Grind.transform.position.y + 2.25f, Grind.transform.position.z);

        Grind.SetActive(true);

    }

    private void killGrind()
    {
        var GrindClone = GameObject.Find("Charge Grind(Clone)");
        if (GrindClone == null) { l.LogWarning("Grind Clone not found!"); return; }
        else
        {
            Destroy(GrindClone);
        }
        return;
    }

    private IEnumerator PierceBomb()
    {
        var Prefab = spawnedBomb;
        if (Prefab == null)
        {
            l.LogWarning("Wave Prefab was not located successfully!");
            yield break;
        }

        Prefab.transform.position = Vector3.zero;
        for (int b = 5; b > 0; b--)
        {
            var Clone = Instantiate(Prefab.transform.gameObject, transform);
            Clone.AddComponent<BombPrep>();

            yield return new SpawnObjectFromGlobalPoolV2
            {
                gameObject = Clone,
                spawnPoint = _control.gameObject,
            };

            Clone.transform.SetParent(null);
            Clone.transform.position = new Vector3(Clone.transform.position.x, 103);
            Clone.SetActive(true);

            yield return new WaitForSeconds(.06f);

        }
    }

    /// <summary>
    /// Add charge bomb prefabs (flame columns) to Phantom's Ground Throw.
    /// </summary>
    private void FlameThrow()
    {
        FsmUtil.AddAction(FsmUtil.GetState(_control, "G Throw"), new InvokeCoroutine(ThrowBomb, true));
    }

    private IEnumerator ThrowBomb()
    {
        var Prefab = spawnedBomb;
        if (Prefab == null)
        {
            l.LogWarning("Bomb Prefab was not located successfully!");
            yield break;
        }
        GameObject? Longpin = null;
        foreach (var action in FsmUtil.GetState(_control, "G Pull Antic").Actions)
        {
            if (action is DecelerateV2 decel)
            {
                Longpin = decel.gameObject.gameObject.value;
            }
        }
        if (Longpin == null) { l.LogWarning("Longpin not found!"); yield break; }
        Prefab.transform.position = Vector3.zero;
        for (int b = 8; b > 0; b--)
        {
            var Clone = Instantiate(Prefab.transform.gameObject, transform);
            Clone.AddComponent<BombPrep>();

            yield return new SpawnObjectFromGlobalPoolV2
            {
                gameObject = Clone,
                spawnPoint = Longpin,
            };

            Clone.transform.SetParent(null);
            Clone.transform.position = new Vector3(Longpin.transform.position.x, 102);
            Clone.SetActive(true);

            yield return new WaitForSeconds(.015f);

        }
    }

    /// <summary>
    /// Prepares a basic dragoon attack for Phase 3 that uses the Last Judge Stomp Wave prefab. Also establishes logic that allows ComboDragoon to function.
    /// </summary>
    private void FlameDragoon()
    {

        //Create a chance of using Dragoon after Piercestitch/Stab 6
        FsmState afterPierce = new FsmState(_control.fsm);
        afterPierce.Name = "Next After Stab";
        FsmUtil.AddState(_control, afterPierce);
        var sendNext = new SendRandomEventV4
        {
            events = [FsmEvent.GetFsmEvent("DRAGOON"), FsmEvent.GetFsmEvent("FINISHED")],
            weights = [1f, 0.6f],
            eventMax = [3, 3],
            missedMax = [4, 4],
            activeBool = false
        };
        afterPierce.Actions = new FsmStateAction[] { sendNext };

        //Repair Dragoon transitions & add pierce/drag path
        FsmUtil.ChangeTransition(_control, "Stab 6", "FINISHED", "Next After Stab");
        FsmUtil.AddTransition(_control, "Next After Stab", "FINISHED", "To Idle");
        FsmUtil.AddTransition(_control, "Next After Stab", "DRAGOON", "Normal Dragoon");
        FsmUtil.ChangeTransition(_control, "Pos", "FINISHED", "Drop Antic");


        //Adjust Dragoon targeting and drop time
        foreach (var action in FsmUtil.GetState(_control, "Pos").Actions)
        {
            if (action is SetPosition2D setPosition)
            {
                setPosition.X = FsmUtil.GetFloatVariable(_control, "Dragoon X");
            }
        }
        foreach (var action in FsmUtil.GetState(_control, "Normal Dragoon").Actions)
        {
            if (action is SetFloatValue setDropValue)
            {
                setDropValue.floatValue = 0.65f;
            }
        }
        foreach (var action in FsmUtil.GetState(_control, "Drop Antic").Actions)
        {
            if (action is Wait wait)
            {
                wait.time = FsmUtil.GetFloatVariable(_control, "Dragoon Drop Time");
            }
        }
        //Decrease time in Dragoon Antic state:
        FsmUtil.AddAction(FsmUtil.GetState(_control, "Dragoon Antic"), new NextFrameEvent { sendEvent = FsmEvent.GetFsmEvent("NEXT") });


        //Add Last Judge Stomp Wave prefab to the Dragoon Blast state
        FsmUtil.AddAction(FsmUtil.GetState(_control, "Dragoon Blast"), new InvokeCoroutine(JudgeStompFetcher, false));
    }

    private IEnumerator JudgeStompFetcher()
    {
        var StompWavePrefab = spawnedWave;
        if (StompWavePrefab == null)
        {
            l.LogWarning("Stomp Wave Prefab was not located successfully!");
            yield break;
        }

        StompWavePrefab.transform.position = Vector3.zero;

        var StWaveClone = Instantiate(StompWavePrefab.transform.gameObject, transform);
        foreach (var action in FsmUtil.GetState(StWaveClone.LocateMyFSM("Control"), "Move").Actions)
        {
            if (action is AccelerateToX aX)
            {
                aX.targetSpeed = 100;
            }
        }
        yield return new SpawnObjectFromGlobalPoolV2
        {
            gameObject = StWaveClone,
            spawnPoint = _control.gameObject,
        };

        StWaveClone.transform.SetParent(null);
        StWaveClone.transform.position = new Vector3(StWaveClone.transform.position.x, 103f, StWaveClone.transform.position.z);
        StWaveClone.SetActive(true);

        //Second Wave
        var StompWvClone = Instantiate(StompWavePrefab.transform.gameObject, transform);
        var stompControl = StompWvClone.LocateMyFSM("Control");
        foreach (var action in FsmUtil.GetState(stompControl, "Move").Actions)
        {
            if (action is AccelerateToX accelerateToX)
            {
                accelerateToX.targetSpeed = -100;
            }
        }
        yield return new SpawnObjectFromGlobalPoolV2
        {
            gameObject = StompWvClone,
            spawnPoint = _control.gameObject,
        };

        StompWvClone.transform.SetParent(null); //if one of the setparents isnt null, phantom gets an NKG style trail (cloak is on fire lmao)
        StompWvClone.transform.position = new Vector3(StompWvClone.transform.position.x, 103f, StompWvClone.transform.position.z);
        StompWvClone.SetActive(true);
    }

    /// <summary>
    /// Add the Last Judge Explosion prefab to Phantom's pin projectile when it hits a surface.
    /// </summary>
    private void ApplyPinExplosion()
    {
        var ExplodeBegin = new FsmState(_control.fsm);
        ExplodeBegin.Name = "Pin Explosion Start";
        ExplodeBegin.Actions = new FsmStateAction[] { new InvokeCoroutine(JudgeExplodeFetcher, true) };
        _control.Fsm.States = _control.FsmStates.Append(ExplodeBegin).ToArray();

        FsmUtil.ChangeTransition(_control, "A Thunk", "FINISHED", "Pin Explosion Start");
        FsmUtil.AddTransition(_control, "Pin Explosion Start", "FINISHED", "A Pull Antic");

    }

    /// <summary>
    /// Gets the Last Judge Explosion prefab and spawns a clone on the Pin Projectile.
    /// </summary>
    /// <returns></returns>
    private IEnumerator JudgeExplodeFetcher()
    {
        var PinProj = GameObject.Find("Pin Projectile");
        var BombPrefab = spawnedExplosion;
        if (BombPrefab == null)
        {
            l.LogWarning("Last Judge Explosion Prefab was not located successfully!");
            yield break;
        }

        BombPrefab.transform.position = Vector3.zero;
        Destroy(BombPrefab.GetComponentInChildren<DamageEnemies>());

        var ExplosionClone = Instantiate(BombPrefab.transform.gameObject, transform);
        ExplosionClone.transform.SetParent(PinProj.transform);

        yield return new SpawnObjectFromGlobalPoolV2
        {
            gameObject = ExplosionClone,
            spawnPoint = PinProj,
            position = new Vector3(5.6f, 0, 0),
            setParent = PinProj,
        };

        ExplosionClone.transform.SetParent(null);
        ExplosionClone.transform.position = new Vector3(PinProj.transform.position.x, PinProj.transform.position.y, ExplosionClone.transform.position.z);
        ExplosionClone.GetComponent<Animator>().enabled = true;
        ExplosionClone.GetComponent<AutoRecycleSelf>().enabled = true;
        ExplosionClone.GetComponent<AudioSource>().enabled = true;

        var damager = ExplosionClone.transform.GetChild(4).gameObject;
        damager.GetComponent<CircleCollider2D>().enabled = true;
        damager.GetComponent<DamageHero>().enabled = true;

    }

    private void ComboDragoon()
    {

        FsmBool comThrow = new FsmBool("Spin Throw?"); //MAYBE TRY PUTTING THESE BACK BC CURRENTLY PHANTOM CANT TELL IF THEY'RE IN COMBO OR NOT
        _control.AddBoolVariable("Spin Throw?");
        comThrow.value = false;
        SetBoolValue yThrow = new SetBoolValue
        {
            boolVariable = comThrow,
            boolValue = true,
            everyFrame = false
        };
        SetBoolValue nThrow = new SetBoolValue
        {
            boolVariable = comThrow,
            boolValue = false,
            everyFrame = false
        };
        _control.AddAction("To Idle", nThrow);

        //Antic for P3 combo dragoon
        FsmState FlameAntic = new FsmState(_control.fsm);
        FlameAntic.Name = "Flame Dragoon Antic";
        FsmUtil.AddState(_control, FlameAntic);

        NextFrameEvent Temp = new NextFrameEvent
        {
            sendEvent = FsmEvent.GetFsmEvent("FINISHED")
        };
        SetIntValue rageJumpRe = new SetIntValue
        {
            intVariable = FsmUtil.GetIntVariable(_control, "Rage Jumps"),
            intValue = 4
        };
        SetBoolValue ragingOn = new SetBoolValue
        {
            boolVariable = FsmUtil.GetBoolVariable(_control, "Raging"),
            boolValue = true
        };
        SetFloatValue dropTime = new SetFloatValue
        {
            floatVariable = FsmUtil.GetFloatVariable(_control, "Dragoon Drop Time"),
            floatValue = 0.36f
        };
        FlameAntic.Actions = new FsmStateAction[] { rageJumpRe, Temp, ragingOn, dropTime, yThrow, new InvokeMethod(DragoonAnimPrep) };
        FsmUtil.AddTransition(_control, "Flame Dragoon Antic", "FINISHED", "Dragoon Antic");

        FsmUtil.ChangeTransition(_control, "Catch Stab 3", "FINISHED", "Flame Dragoon Antic");

        //Stop flame dragoon from having a chance to repeat on P3 enter
        SetBoolValue ragingOff = new SetBoolValue
        {
            boolVariable = FsmUtil.GetBoolVariable(_control, "Raging"),
            boolValue = false
        };
        FsmUtil.AddAction(FsmUtil.GetState(_control, "Normal Dragoon"), ragingOff);

        FsmUtil.ChangeTransition(FsmUtil.GetState(_control, "Dragoon Blast"), "FINISHED", "Repeat?");
        FsmUtil.ChangeTransition(FsmUtil.GetState(_control, "Repeat?"), "REPEAT", "Dragoon Launch");

        //Add state to check if combo telegraph should be displayed
        FsmState FocusStart = new FsmState(_control.fsm);
        FocusStart.Name = "Focus?";
        FsmUtil.AddState(_control, FocusStart);
        FsmUtil.ChangeTransition(_control, "Dragoon Antic", "NEXT", "Focus?");
        BoolTest isMad = new BoolTest
        {
            boolVariable = FsmUtil.GetBoolVariable(_control, "Raging"),
            isTrue = FsmEvent.GetFsmEvent("NEXT"),
            isFalse = FsmEvent.GetFsmEvent("FINISHED"),
            everyFrame = false
        };
        FocusStart.Actions = new FsmStateAction[] { isMad };
        FsmUtil.AddTransition(_control, "Focus?", "FINISHED", "Dragoon Launch");
        FsmUtil.AddAction(_control, "Dragoon Launch", new InvokeMethod(RestoreDragoonAnim));

        //Add state to choose combo variation
        FsmState Combo = new FsmState(_control.fsm);
        Combo.Name = "Combo Choice";
        FsmUtil.AddState(_control, Combo);
        FsmUtil.AddTransition(FocusStart, "NEXT", "Combo Choice");

        FsmInt comboPicked = new FsmInt("Combo Picked");
        comboPicked.Value = 3;
        _control.FsmVariables.intVariables = _control.FsmVariables.intVariables.Append(comboPicked).ToArray();

        RandomInt choice = new RandomInt
        {
            min = 0,
            max = 3,
            storeResult = comboPicked,
            inclusiveMax = true,
            noRepeat = true,
        };

        Combo.Actions = new FsmStateAction[] { choice, new InvokeMethod(DragoonAnimPrep), new NextFrameEvent { sendEvent = FsmEvent.GetFsmEvent("FINISHED") } };

        //Telegraph state
        FsmState DeepFocus = new FsmState(_control.fsm);
        DeepFocus.Name = "Deep Focus";
        FsmUtil.AddState(_control, DeepFocus);
        FsmUtil.AddTransition(Combo, "FINISHED", "Deep Focus");
        tk2dPlayAnimAfterPreviousComplete prep = new tk2dPlayAnimAfterPreviousComplete
        {
            Target = new FsmOwnerDefault { ownerOption = OwnerDefaultOption.UseOwner },
            AnimName = "Dragoon Antic",
            StoreDidPlay = false
        };
        Wait FocusTime = new Wait
        {
            time = 2.55f,
            finishEvent = FsmEvent.GetFsmEvent("FINISHED")
        };
        SetRecoilSpeed rec = new SetRecoilSpeed
        {
            target = new FsmOwnerDefault { ownerOption = OwnerDefaultOption.UseOwner },
            newRecoilSpeed = 2f
        };
        DeepFocus.Actions = new FsmStateAction[] { prep, FocusTime, rec, new InvokeCoroutine(FocusProcess, false) };
        FsmUtil.AddTransition(DeepFocus, "FINISHED", "Dragoon Launch");

        //New state for combo positioning. This skips vanilla Pos state if Raging == true.
        FsmState ComPos = new FsmState(_control.fsm);
        ComPos.Name = "Combo Pos";
        FsmUtil.AddState(_control, ComPos);

        BoolTest isMad2 = new BoolTest
        {
            boolVariable = FsmUtil.GetBoolVariable(_control, "Raging"),
            isTrue = FsmEvent.GetFsmEvent("NEXT"),
            everyFrame = false
        };
        FsmUtil.AddAction(FsmUtil.GetState(_control, "Dragoon Away"), isMad2);
        FsmUtil.AddTransition(ComPos, "FINISHED", "Drop Antic");

        ComPos.Actions = new FsmStateAction[] { new SetMeshRenderer {
            gameObject = new FsmOwnerDefault { ownerOption = OwnerDefaultOption.UseOwner }, active = false },
            _control.GetState("Dragoon Roar").Actions[0],
            new InvokeMethod(SetComboPos)
        };

        //Enable DamageHero for dragoon down:
        _control.AddAction("Dragoon Down", _control.GetState("Dragoon Launch").Actions[1]);

        //States for checking if Spin Throw should occur
        FsmState SpinTest = new FsmState(_control.fsm);
        SpinTest.Name = "Spin Throw Test";
        FsmUtil.AddState(_control, SpinTest);

        BoolTest spinBoolCheck = new BoolTest
        {
            boolVariable = comThrow,
            isTrue = FsmEvent.GetFsmEvent("NEXT"),
            isFalse = FsmEvent.GetFsmEvent("FINISHED"),
            everyFrame = false
        };
        FsmUtil.AddAction(FsmUtil.GetState(_control, "Dragoon Away"), isMad2);
        FsmUtil.AddTransition(_control, "Dragoon Away", "NEXT", "Spin Throw Test");
        FsmUtil.AddTransition(SpinTest, "FINISHED", "Combo Pos");
        SpinTest.Actions = new FsmStateAction[] { spinBoolCheck };

        FsmState TEST2 = new FsmState(_control.fsm);
        TEST2.Name = "Spin Throw Test 2";
        FsmUtil.AddState(_control, TEST2);
        IntCompare JumpNum = new IntCompare
        {
            integer1 = FsmUtil.GetIntVariable(_control, "Rage Jumps"),
            integer2 = 2,
            equal = FsmEvent.GetFsmEvent("NEXT"),
            greaterThan = FsmEvent.GetFsmEvent("FINISHED"),
            lessThan = FsmEvent.GetFsmEvent("FINISHED"),
            everyFrame = false
        };
        TEST2.Actions = new FsmStateAction[] { JumpNum };

        FsmState TEST3 = new FsmState(_control.fsm);
        TEST3.Name = "Spin Throw Test 3";
        FsmUtil.AddState(_control, TEST3);
        IntCompare ComboNum = new IntCompare
        {
            integer1 = FsmUtil.GetIntVariable(_control, "Combo Picked"),
            integer2 = 2,
            equal = FsmEvent.GetFsmEvent("NEXT"),
            greaterThan = FsmEvent.GetFsmEvent("NEXT"),
            lessThan = FsmEvent.GetFsmEvent("FINISHED"),
            everyFrame = false
        };
        TEST3.Actions = new FsmStateAction[] { ComboNum };
        FsmUtil.AddTransition(SpinTest, "NEXT", "Spin Throw Test 2");
        FsmUtil.AddTransition(TEST2, "NEXT", "Spin Throw Test 3");
        FsmUtil.AddTransition(TEST2, "FINISHED", "Combo Pos");
        FsmUtil.AddTransition(TEST3, "FINISHED", "Combo Pos");


        //Handle focus visuals for different dragoon types
        _control.AddAction("Flame Dragoon Antic", new InvokeMethod(FocusHide));
        _control.AddAction("Normal Dragoon", new InvokeMethod(FocusShow));
    }


    /// <summary>
    /// Add the Spin Throw attack. This should be called after ComboDragoon().
    /// </summary>
    private void SThrow()
    {
        FsmState Twirl = new FsmState(_control.fsm);
        Twirl.Name = "S Throw Twirl";
        FsmUtil.AddState(_control, Twirl);
        Tk2dPlayAnimationWithEvents twirlAnim = new Tk2dPlayAnimationWithEvents
        {
            gameObject = new FsmOwnerDefault { gameObject = gameObject, ownerOption = OwnerDefaultOption.UseOwner },
            clipName = "Final Parry Appear",
            animationCompleteEvent = FsmEvent.GetFsmEvent("FINISHED")

        };
        Wait insure = new Wait { time = 0.45f, finishEvent = FsmEvent.GetFsmEvent("FINISHED") }; //0.15f is quite good
        Twirl.Actions = new FsmStateAction[] { insure, twirlAnim, new InvokeMethod(SThrowPos) };

        _control.AddTransition("Spin Throw Test 3", "NEXT", "S Throw Twirl");

        FsmState SLock = new FsmState(_control.fsm);
        SLock.Name = "S Throw Lock";
        _control.AddState(SLock);
        SLock.Actions = _control.GetState("Throw Lock").Actions;

        FsmUtil.AddTransition(Twirl, "FINISHED", "S Throw Lock");

        FsmState SL = new FsmState(_control.fsm);
        SL.Name = "S Throw Lock L";
        _control.AddState(SL);
        SL.Actions = _control.GetState("Lock L").Actions;

        FsmState SR = new FsmState(_control.fsm);
        SR.Name = "S Throw Lock R";
        _control.AddState(SR);
        SR.Actions = new FsmStateAction[] { new FloatClamp
        {
            floatVariable = _control.GetFloatVariable("Angle"),
            minValue = 280,
            maxValue = 360,
            everyFrame = false,
        } };

        _control.AddTransition("S Throw Lock", "R", "S Throw Lock R");
        _control.AddTransition("S Throw Lock", "L", "S Throw Lock L");


        FsmState Antic = new FsmState(_control.fsm);
        Antic.Name = "S Throw Antic";
        _control.AddState(Antic);
        var a = _control.GetState("A Throw Antic");
        Antic.Actions = new FsmStateAction[]
        {
            a.Actions[1], a.Actions[3], a.Actions[5], a.Actions[6], a.Actions[7], a.Actions[8],
            new NextFrameEvent{ sendEvent = FsmEvent.GetFsmEvent("FINISHED") }
        };

        _control.AddTransition("S Throw Lock R", "FINISHED", "S Throw Antic");
        _control.AddTransition("S Throw Lock L", "FINISHED", "S Throw Antic");

        FsmState Flipper = new FsmState(_control.fsm);
        Flipper.Name = "S Flip?";
        _control.AddState(Flipper);
        Flipper.Actions = _control.GetState("Flip?").Actions;

        _control.AddTransition("S Throw Antic", "FINISHED", "S Flip?");

        FsmState SThrow = new FsmState(_control.fsm);
        SThrow.Name = "S Throw";
        _control.AddState(SThrow);
        SThrow.Actions = new FsmStateAction[] {};
        FsmStateAction[] throwActions = _control.GetState("A Throw").Actions;
        var va = (SetVelocityAsAngle)throwActions[9];
        va.speed = 50.25f;
        FsmGameObject PinProj = va.gameObject.gameObject;
        int index = 0;
        foreach (var action in throwActions)
        {
            if(index != 11 && index != 9)
            {
                _control.AddAction("S Throw", action);
            }
            index++;
        }
        _control.AddAction("S Throw", new SetVelocityAsAngle
        {
            gameObject = new FsmOwnerDefault { gameObject = PinProj, ownerOption = OwnerDefaultOption.SpecifyGameObject },
            angle = _control.GetFloatVariable("Angle"),
            speed = 58.75f,
            everyFrame = false
        });

        _control.AddTransition("S Flip?", "FINISHED", "S Throw");

        FsmState SThunk = new FsmState(_control.fsm);
        SThunk.Name = "S Thunk";
        _control.AddState(SThunk);
        SThunk.Actions = _control.GetState("A Thunk").Actions;

        _control.AddTransition("S Throw", "THUNK", "S Thunk");

        FsmState SDash = new FsmState(_control.fsm);
        SDash.Name = "S Dash";
        _control.AddState(SDash);
        SDash.Actions = _control.GetState("A Dash").Actions;
        var v = (SetVelocityAsAngle)SDash.Actions[6];
        v.speed = 70f;

        _control.AddAction("S Dash", new InvokeCoroutine(JudgeExplodeFetcher, true));
        _control.AddTransition("S Thunk", "FINISHED", "S Dash");


        FsmState SEnd = new FsmState(_control.fsm);
        SEnd.Name = "S End";
        _control.AddState(SEnd);
        var PullActs = _control.GetState("A Catch").Actions;
        SEnd.Actions = new FsmStateAction[] {new Tk2dPlayAnimationWithEvents
        {
            gameObject = new FsmOwnerDefault{ ownerOption = OwnerDefaultOption.UseOwner },
            clipName = "Tele Out",
            animationCompleteEvent = FsmEvent.GetFsmEvent("FINISHED")
        },
        _control.GetState("Idle").Actions[0],
        PullActs[0], PullActs[3], PullActs[8], PullActs[9]
        };

        _control.AddTransition("S Dash", "PULL", "S End");
        _control.AddTransition("S End", "FINISHED", "Combo Pos");

    }


    private void FocusHide()
    {
        var f = _control.transform.GetChild(12);
        var focusGO = f.gameObject;
        if (focusGO == null) { l.LogWarning("Dragoon Focus GameObject not found!"); }
        else
        {
            focusGO.transform.localPosition = new Vector3(0, -100, 0);
        }

    }
    private void FocusShow()
    {
        var f = _control.transform.GetChild(12);
        var focusGO = f.gameObject;
        if (focusGO == null) { l.LogWarning("Dragoon Focus GameObject not found!"); }
        else
        {
            focusGO.transform.localPosition = new Vector3(0, 0, 0);
        }
    }

    private void SThrowPos()
    {
        float heroX = _heroTransform.position.x;
        float xOff = UnityEngine.Random.Range(-3.5f, -3.5f);
        float yOff = UnityEngine.Random.Range(-0.54f, 2f);

        if (heroX < 84.5f) // if Hornet is to left side of arena's center on x axis
        {
            gameObject.transform.position = new Vector3(80+xOff, 108+yOff);
        }
        else
        {
            gameObject.transform.position = new Vector3(89+xOff, 108+yOff);
        }
        //Make Phantom visible
        gameObject.GetComponent<MeshRenderer>().enabled = true;
        return;
    }

    
   

    private IEnumerator FocusProcess()
    {
        var f = _control.transform.GetChild(12);
        var focusGO = f.gameObject;
        if (focusGO == null) { l.LogWarning("Dragoon Focus GameObject not found!"); }

        var C1 = Instantiate(focusGO);
        C1.GetComponent<DeactivateAfterDelay>().time = 0.8f;
        var C2 = Instantiate(focusGO);
        C2.GetComponent<DeactivateAfterDelay>().time = 0.55f;
        var C3 = Instantiate(focusGO);
        C3.GetComponent<DeactivateAfterDelay>().time = 0.55f;
        var C4 = Instantiate(focusGO);
        C4.GetComponent<DeactivateAfterDelay>().time = 0.7f;


        var c = FsmUtil.GetIntVariable(_control, "Combo Picked");


        if (c.Value == 0)
        {
            C1.transform.position = new Vector3(76, 104.185f, -0.0067f);
            C2.transform.position = new Vector3(75f, 104.185f, -0.0067f);
            C3.transform.position = new Vector3(92.5f, 104.185f, -0.0067f);
            C4.transform.position = new Vector3(79, 104.185f, -0.0067f);
        }
        else
        {
            if (c.Value == 1)
            {
                C1.transform.position = new Vector3(88.5f, 104.185f, -0.0067f);
                C2.transform.position = new Vector3(76.5f, 104.185f, -0.0067f);
                C3.transform.position = new Vector3(89.5f, 104.185f, -0.0067f);
                C4.transform.position = new Vector3(92, 104.185f, -0.0067f);
            }
            else
            {
                if (c.Value == 2)
                {
                    C1.transform.position = new Vector3(76, 104.2494f, -0.0067f);
                    C2.transform.position = new Vector3(80, 104.2494f, -0.0067f);
                    C3.transform.position = new Vector3(88, 104.2494f, -0.0067f);
                    C4.transform.position = new Vector3(92, 104.2494f, -0.0067f);
                }
                else
                {
                    if (c.Value == 3)
                    {
                        C1.transform.position = new Vector3(92, 104.185f, -0.0067f);
                        C2.transform.position = new Vector3(88, 104.185f, -0.0067f);
                        C3.transform.position = new Vector3(80, 104.185f, -0.0067f);
                        C4.transform.position = new Vector3(76, 104.185f, -0.0067f);
                    }
                }
            }
        }

        C1.SetActive(true);
        yield return new WaitForSeconds(0.8f);

        C2.SetActive(true);
        yield return new WaitForSeconds(0.55f);

        C3.SetActive(true);
        yield return new WaitForSeconds(0.55f);

        C4.SetActive(true);

    }

    private void SetComboPos()
    {
        var c = FsmUtil.GetIntVariable(_control, "Combo Picked");
        var j = FsmUtil.GetIntVariable(_control, "Rage Jumps");
        if (c.value == 0)
        {
            if (j.value == 4)
            {
                gameObject.transform.position = new Vector3(76, 104.2494f);
            }
            else
            {
                if (j.value == 3)
                {
                    gameObject.transform.position = new Vector3(75.85f, 104.2494f);
                }
                else
                {
                    if (j.value == 2)
                    {
                        gameObject.transform.position = new Vector3(92.5f, 104.2494f);
                    }
                    else
                    {
                        if (j.value == 1)
                        {
                            gameObject.transform.position = new Vector3(79, 104.2494f);
                        }
                    }
                }
            }
        }
        else if (c.value == 1)
        {
            if (j.value == 1)
            {
                gameObject.transform.position = new Vector3(88.5f, 104.2494f);
            }
            else
            {
                if (j.value == 2)
                {
                    gameObject.transform.position = new Vector3(89.5f, 104.2494f);
                }
                else
                {
                    if (j.value == 3)
                    {
                        gameObject.transform.position = new Vector3(76.5f, 104.2494f);
                    }
                    else
                    {
                        if (j.value == 4)
                        {
                            gameObject.transform.position = new Vector3(92, 104.2494f);
                        }
                    }
                }
            }
        }
        else if (c.value == 2)
        {
            if (j.value == 4)
            {
                gameObject.transform.position = new Vector3(74.8f, 104.2494f);
            }
            if (j.value == 3)
            {
                gameObject.transform.position = new Vector3(80.1f, 104.2494f);
            }
            else
            {
                if (j.value == 2)
                {
                    gameObject.transform.position = new Vector3(88.9f, 104.2494f);
                }
                else
                {
                    if (j.value == 1)
                    {
                        gameObject.transform.position = new Vector3(94.2f, 104.2494f);
                    }
                }
            }
        }
        else if (c.value == 3)
        {
            if (j.value == 4)
            {
                gameObject.transform.position = new Vector3(94.2f, 104.2494f, -0.0067f);
            }
            if (j.value == 3)
            {
                gameObject.transform.position = new Vector3(88.9f, 104.2494f, -0.0067f);
            }
            else
            {
                if (j.value == 2)
                {
                    gameObject.transform.position = new Vector3(80.1f, 104.2494f, -0.0067f);
                }
                else
                {
                    if (j.value == 1)
                    {
                        gameObject.transform.position = new Vector3(74.8f, 104.2494f, -0.0067f);
                    }
                }
            }
        }

        _control.SendEvent("FINISHED");

    }

    /// <summary>
    /// Alters the Dragoon Antic animation for use in P3's Combo Dragoon windup.
    /// </summary>
    private void DragoonAnimPrep()
    {
        var antAnim = gameObject.GetComponent<tk2dSpriteAnimator>().library.GetClipByName("Dragoon Antic");
        tk2dSpriteAnimationFrame[] newAnt = new tk2dSpriteAnimationFrame[4];
        for (int f = 0; f < 4; f++)
        {
            newAnt[f] = antAnim.GetFrame(f);
        }
        antAnim.frames = newAnt;
        antAnim.wrapMode = tk2dSpriteAnimationClip.WrapMode.Loop;
    }

    private void RestoreDragoonAnim()
    {
        var antAnim = gameObject.GetComponent<tk2dSpriteAnimator>().library.GetClipByName("Dragoon Antic");
        if (vanillaDragoon == null) { l.LogWarning("Vanilla Dragoon Antic Animation was not saved or fetched properly!"); return; }
        antAnim.frames = vanillaDragoon;
    }


    private void DarkenFog()
    {

        var fog = GameObject.Find("Boss Scene").transform.GetChild(17);

        Transform? BG = fog.GetChild(0);
        BG.GetComponent<SetMaterialPropertyBlocks>().VertexColor = new Color { a = 1, b = 0.15f, g = 0.15f, r = 0.15f };

        Transform? FG = fog.GetChild(1);
        FG.GetComponent<SetMaterialPropertyBlocks>().VertexColor = new Color { a = .4f, b = 0, g = 0.2f, r = 0.62f };
        return;
    }

    /// <summary>
    /// Raise Phantom during death. There is already a state for this, but it is no longer passed through due to Fleeting Phantom's changed state transitions.
    /// </summary>
    private void DieLift()
    {
        if(gameObject.transform.position.y >= 106)
        {
            return;
        }
        gameObject.transform.SetPositionY(105);
    }
    private void PrepDeath()
    {

        Tk2dPlayAnimationWithEvents d = (Tk2dPlayAnimationWithEvents)_control.GetState("Final Parry").Actions[6];
        d.clipName = "Death Stagger";
        _control.AddAction("Final Parry", new NextFrameEvent { sendEvent = FsmEvent.GetFsmEvent("NEXT") });
        _control.ChangeTransition("Final Parry", "NEXT", "Death Steam");

        var f = _control.GetState("Final Parry");
        f.Actions[16].enabled = false;
        f.Actions[13].enabled = false;
        f.Actions[12].enabled = false;

        _control.AddAction("Death Steam", new InvokeMethod(DieLift));
        _control.AddAction("Death Explode", new SetMeshRenderer { gameObject = new FsmOwnerDefault { ownerOption = OwnerDefaultOption.UseOwner }, active = false });

    }
}