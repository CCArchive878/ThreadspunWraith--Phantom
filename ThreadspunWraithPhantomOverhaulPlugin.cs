using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using Silksong.AssetHelper.ManagedAssets;
using Silksong.FsmUtil;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace ThreadspunWraithPhantomOverhaul;

[BepInAutoPlugin(id: "io.github.ccarchive878.threadspunwraithphantomoverhaul")]
[BepInDependency("org.silksong-modding.assethelper")]
[BepInDependency("org.silksong-modding.fsmutil")]

public partial class ThreadspunWraithPhantomOverhaulPlugin : BaseUnityPlugin
{

    private static Harmony _harmony = null!;

    private ManagedAsset<GameObject> _wraith;
    private ManagedAsset<GameObject> _chargeBomb;
    private ManagedAsset<GameObject> _explosion;
    private ManagedAsset<GameObject> _stompWave;
    private ManagedAsset<GameObject> _chargeGrind;
    private ManagedAsset<GameObject> _flintEffects;

    private int attempts;

    private void Awake()
    {

        // Put your initialization logic here
        Logger.LogInfo($"Plugin {Name} ({Id}) has loaded!");
        _harmony = new Harmony("ThreadspunWraithPhantomOverhaul");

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

        AssetManager.LoadTextures();


        SceneManager.activeSceneChanged += OnSceneChange;
    }

    private void OnSceneChange(Scene oldScene, Scene newScene)
    {

        if (newScene.name == "Organ_01")
        {
            Logger.LogInfo("Organ entered...");
            if (GameManager.GetSaveStatsFromData(GameManager.instance.GetSaveGameData(PlayerData.instance.profileID))
           .saveGameData.playerData.defeatedPhantom != true)
            {
                Logger.LogInfo("Phantom not defeated on this save file, therefore patching in modded boss");
                var PhantomMod = GameObject.Find("Phantom").GetComponent<FleetingWraith>();
                if (PhantomMod != null)
                {
                    attempts++;
                    Logger.LogMessage("You've attempted this mod " + attempts + " times this session. Good luck!");
                    _harmony.UnpatchSelf();

                }
                else
                {
                    attempts = 1;
                    Logger.LogMessage("You've attempted this mod " + attempts + " times this session. Good luck!");
                }
                _harmony.PatchAll(typeof(PhantomPatches));
                return;
            }
            else
            {
                Logger.LogMessage("Phantom is already defeated in this save file!");
                return;
            }
        }
        else
        {
            return;
        }
    }

}



internal class BombPrep : MonoBehaviour
{
    /// <summary>
    /// Prepares the Charge Bomb asset for use in Phantom's arena. This is a version of the method that is applied on instantiating a charge bomb.
    /// </summary>
    private void Awake()
    {
        var BombGO = gameObject;
        var bombControl = BombGO.LocateMyFSM("Control");
        FsmUtil.GetState(bombControl, "Antic").Actions[2].enabled = false;

    }

}


/// <summary>
/// Alter Wraith behaviour for Phase 2.
/// </summary>
internal class WraithAdds : MonoBehaviour
{
    private HealthManager? healthManager = null;
    private void Awake()
    {
        ModifyFsm();

    }
    string? DashType = null;


    /// <summary>
    /// Modifies the Wraith behaviour.
    /// </summary>
    private void ModifyFsm()
    {
        ManualLogSource Log = BepInEx.Logging.Logger.CreateLogSource("ComponentLogger");


        var wraithControl = gameObject.LocateMyFSM("Control");
        var fsm = wraithControl.fsm;
        FsmOwnerDefault Owner = new FsmOwnerDefault
        {
            gameObject = wraithControl.gameObject,
            ownerOption = OwnerDefaultOption.SpecifyGameObject
        };

        HealthManager wraithHealth = wraithControl.gameObject.GetComponent<HealthManager>();
        healthManager = wraithHealth;

        GameObject PhanGO = GameObject.Find("Phantom");
        PlayMakerFSM PhantomPlayMaker = PhanGO.GetComponent<PlayMakerFSM>();
        if (PhantomPlayMaker == null) { Log.LogWarning("PlayMakerFSM component in Phantom's GameObject was not found. . ."); return; }
        FsmOwnerDefault Phantom = new FsmOwnerDefault //CURRENTLY UNUSED i think
        {
            gameObject = PhanGO,
            ownerOption = OwnerDefaultOption.SpecifyGameObject
        };

        DashType = PhantomPlayMaker.ActiveStateName;


        FsmState? idleState = null;
        FsmState? chAnticOne = null;
        FsmState? chargeState = null;
        FsmState? grabEndState = null;

        foreach (var state in fsm.States)
        {

            if (state.Name == "Idle")
            {
                idleState = state;
            }
            if (state.Name == "Charge Antic 1")
            {
                chAnticOne = state;
            }
            if (state.Name == "Charge")
            {
                chargeState = state;
            }
            if (state.Name == "Dmg Pause")
            {
                grabEndState = state;
            }
            if (state.Name == "Cam Wait")
            {
                state.Actions = new FsmStateAction[] { new InvokeMethod(Kill) };
            }

        }

        if (idleState == null) { Log.LogWarning("Wraith idle state not found!"); return; }
        if (chAnticOne == null) { Log.LogWarning("Wraith Charge Antic One not found!"); return; }
        if (chargeState == null) { Log.LogWarning("Wraith Charge not found!"); return; }
        if (grabEndState == null) { Log.LogWarning("Wraith Dmg Pause state not found!"); return; }



        FsmFloat X = new FsmFloat("Wraith X");
        wraithControl.FsmVariables.floatVariables = wraithControl.FsmVariables.floatVariables.Append(X).ToArray();
        FsmFloat Y = new FsmFloat("Wraith Y");
        wraithControl.FsmVariables.floatVariables = wraithControl.FsmVariables.floatVariables.Append(Y).ToArray();
        foreach (var action in idleState.Actions)
        {
            if (action is GetPosition getPosition)
            {
                getPosition.x = X;
                getPosition.y = Y;
            }
        }


        FsmFloat WraithAngle = new FsmFloat("Wraith To Target");
        wraithControl.FsmVariables.floatVariables = wraithControl.FsmVariables.floatVariables.Append(WraithAngle).ToArray();



        FloatCompare DropOrDash = new FloatCompare
        {
            float1 = Y,
            float2 = 120f,
            tolerance = 0f,
            greaterThan = FsmEvent.GetFsmEvent("L"),
            equal = FsmEvent.GetFsmEvent("L"),
            lessThan = FsmEvent.GetFsmEvent("R"),

        };

        FsmUtil.RemoveActionsOfType<CheckAlertRangeByName>(wraithControl, "Idle");
        idleState.Actions = idleState.Actions.Append(DropOrDash).ToArray();

        FsmState PauseA = new FsmState(fsm);
        PauseA.Name = "Dash Pause 1";
        fsm.States = fsm.States.Append(PauseA).ToArray();
        PauseA.Actions = new FsmStateAction[] { new Wait { time = 0.04f, finishEvent = FsmEvent.GetFsmEvent("FINISHED") } };

        FsmState PauseB = new FsmState(fsm);
        PauseB.Name = "Dash Pause 2";
        fsm.States = fsm.States.Append(PauseB).ToArray();
        PauseB.Actions = new FsmStateAction[] { new InvokeMethod(AnglePicker), new Wait { time = 0.68f, finishEvent = FsmEvent.GetFsmEvent("FINISHED") } };

        FsmState Scream = new FsmState(fsm);
        Scream.Name = "Dash Scream";
        fsm.States = fsm.States.Append(Scream).ToArray();
        Scream.Actions = new FsmStateAction[] { };

        foreach (var action in chAnticOne.Actions)
        {
            if (action is PlayAudioEventRandom || action is PlayParticleEmitter || action is ClampAngleByScale || action is Tk2dPlayAnimationWithEvents)
            {
                Scream.Actions = Scream.Actions.Append(action).ToArray();
            }
        }






        //Alter the Charge state
        FsmUtil.RemoveActionsOfType<Wait>(wraithControl, "Charge");
        FsmUtil.RemoveActionsOfType<DecelerateV2>(wraithControl, "Charge");

        foreach (var action in chargeState.Actions)
        {
            if (action is SetVelocityAsAngle setVelocityAsAngle)
            {
                setVelocityAsAngle.angle = WraithAngle;
                setVelocityAsAngle.speed = 50f;
            }
        }




        FsmFloat WX = new FsmFloat("Wraith X Position");
        wraithControl.FsmVariables.floatVariables = wraithControl.FsmVariables.floatVariables.Append(WX).ToArray();
        FsmFloat WY = new FsmFloat("Wraith Y Position");
        wraithControl.FsmVariables.floatVariables = wraithControl.FsmVariables.floatVariables.Append(WY).ToArray();

        GetPosition ChargePos = new GetPosition
        {
            gameObject = Owner,
            vector = new FsmVector3 { value = new Vector3(0, 0, 0) },
            x = WX,
            y = WY,
            z = 0,
            space = 0,
            everyFrame = true
        };
        FsmUtil.AddAction(wraithControl, "Charge", ChargePos);

        FloatCompare FloorHit = new FloatCompare
        {
            float1 = WY,
            float2 = 103f,
            tolerance = 0f,

            lessThan = FsmEvent.GetFsmEvent("FINISHED"),
            everyFrame = true
        };
        FsmUtil.AddAction(wraithControl, "Charge", FloorHit);


        FloatCompare RightWallHit = new FloatCompare
        {
            float1 = WX,
            float2 = 96.5f,
            tolerance = 0f,
            greaterThan = FsmEvent.GetFsmEvent("FINISHED"),
            equal = FsmEvent.GetFsmEvent("FINISHED"),
            everyFrame = true
        };
        FsmUtil.AddAction(wraithControl, "Charge", RightWallHit);


        FloatCompare LeftWallHit = new FloatCompare
        {
            float1 = WX,
            float2 = 71.5f,
            tolerance = 0f,
            lessThan = FsmEvent.GetFsmEvent("FINISHED"),
            equal = FsmEvent.GetFsmEvent("FINISHED"),
            everyFrame = true
        };
        FsmUtil.AddAction(wraithControl, "Charge", LeftWallHit);

        FsmUtil.AddAction(wraithControl, "Charge", new InvokeMethod(ScaleFix));




        //Kill after charge
        FsmState Dmg = new FsmState(fsm);
        Dmg.Name = "Damage Wraith";
        fsm.States = fsm.States.Append(Dmg).ToArray();
        TakeDamage KillWraith = new TakeDamage
        {
            Target = wraithHealth.gameObject,
            AttackType = 1,
            CircleDirection = false,
            DamageDealt = 999,
            Direction = 0,
            IgnoreInvulnerable = true,
            MagnitudeMultiplier = 1,
            MoveAngle = 0,
            MoveDirection = false,
            Multiplier = 1,
            SpecialType = 1,
        };
        Dmg.Actions = new FsmStateAction[] { KillWraith, new Wait { time = 0.72f, finishEvent = FsmEvent.GetFsmEvent("FINISHED") } };







        //Starting Transitions:

        FsmUtil.AddTransition(idleState, "L", "Start Chase");
        FsmUtil.AddTransition(idleState, "R", "Dash Pause 1");
        FsmUtil.AddTransition(PauseA, "FINISHED", "Dash Pause 2");
        FsmUtil.AddTransition(PauseB, "FINISHED", "Dash Scream");
        FsmUtil.AddTransition(Scream, "FINISHED", "Charge Antic 2");



        //Charge state -> Kill state
        FsmUtil.ChangeTransition(chargeState, "FINISHED", "Damage Wraith");
        FsmUtil.ChangeTransition(grabEndState, "FINISHED", "Damage Wraith");
        FsmUtil.AddTransition(Dmg, "FINISHED", "Idle"); //Shouldn't happen



        wraithControl.gameObject.transform.SetParent(null);
        wraithControl.gameObject.transform.SetLocalPositionAndRotation(transform.localPosition, Quaternion.Euler(0, 0, 0));

    }


    string s;
    float w;
    float p;
    /// <summary>
    /// Makes Wraith rotate in the direction of Phantom's dash. 
    /// ///</summary>
    private void AnglePicker()
    {
        ManualLogSource Log = BepInEx.Logging.Logger.CreateLogSource("ComponentLogger");

        if (DashType == null) { Log.LogWarning("Phantom's Dash State was not recorded by Wraith Clone!"); return; }

        var wraithControl = gameObject.LocateMyFSM("Control");
        var a = FsmUtil.GetFloatVariable(wraithControl, "Wraith To Target");
        if (a == null) { Log.LogWarning("WraithAngle/Wraith To Target variable was not found!"); return; }

        GameObject PhanGO = GameObject.Find("Phantom");
        PlayMakerFSM PhantomControl = PhanGO.GetComponent<PlayMakerFSM>();
        if (PhantomControl == null) { Log.LogWarning("Phantom's Control FSM was not found. . ."); return; }

        var pA = FsmUtil.GetFloatVariable(PhantomControl, "Angle");
        if (pA == null) { Log.LogWarning("Phantom's Angle variable was not found!"); return; }




        switch (DashType)
        {
            case ("G Dash"):
                s = "G Dash";
                w = wraithControl.gameObject.transform.position.x;
                p = PhanGO.transform.position.x;
                if (p >= w) { a.Value = 0; }
                else { a.Value = 180; }
                break;
            case ("A Dash"): //Phantom's Air Throw uses the Angle variable, aquired and saved here as variable pA. Custom Dash states and vanilla ground throw are handled by manually checking state and setting the angle
                s = "A Dash";
                w = wraithControl.gameObject.transform.position.x;
                p = PhanGO.transform.position.x;
                a.Value = pA.Value;
                break;
            case ("Dash Right Down"):
                s = "Dash Right Down";
                w = wraithControl.gameObject.transform.position.x;
                p = PhanGO.transform.position.x;
                a.Value = 310;
                break;
            case ("Dash Left Down"):
                s = "Dash Left Down";
                w = wraithControl.gameObject.transform.position.x;
                p = PhanGO.transform.position.x;
                a.Value = 230;
                break;
            case ("Short Dash"):
                s = "Short Dash";
                w = wraithControl.gameObject.transform.position.x;
                p = PhanGO.transform.position.x;
                if (p >= w) { a.Value = 0; }
                else { a.Value = 180; }
                break;
            case ("Short Air Dash"):
                s = "Short Air Dash";
                w = wraithControl.gameObject.transform.position.x;
                p = PhanGO.transform.position.x;
                if (p >= w) { a.Value = 0; }
                else { a.Value = 180; }
                break;
            case ("Mist Dragoon Spawn State"):
                s = "Mist Dragoon Spawn State";
                a.Value = 270;


                break;
        }
        return;
    }


    private void ScaleFix()
    {
        ManualLogSource Log = BepInEx.Logging.Logger.CreateLogSource("ComponentLogger");

        var wraithControl = gameObject.LocateMyFSM("Control");
        var sprite = wraithControl.gameObject.GetComponent<tk2dSprite>();
        var WS = wraithControl.transform.GetScaleX();
        if (s == "Mist Dragoon Spawn State")
        {
            if (WS == -1) { sprite.FlipX = true; }
            return;
        }

        if (w < p) //wraith left of phantom, going right
        {
            if (WS == -1)
            {
                if (s == "G Dash") { sprite.FlipX = true; }
                if (s == "A Dash") { sprite.FlipX = true; }
                if (s == "Short Air Dash") { sprite.FlipX = true; }
                if (s == "Short Dash") { sprite.FlipX = true; }
                if (s == "Dash Right Down") { sprite.FlipX = true; }


            }
        }
        //wraith right of Phantom, going left
        else
        {
            if (WS == 1)
            {
                if (s == "G Dash") { sprite.FlipX = true; }
                if (s == "A Dash") { sprite.FlipX = true; }
                if (s == "Short Air Dash") { sprite.FlipX = true; }
                if (s == "Short Dash") { sprite.FlipX = true; }
                if (s == "Dash Right Down") { sprite.FlipX = true; }
            }
        }
    }

    private void Kill()
    {
        Destroy(gameObject);
    }

}
