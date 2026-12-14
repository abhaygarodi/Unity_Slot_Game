using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.EditorTools
{
    /// <summary>
    /// Creates the Animator controllers and clips in Assets/Animations.
    /// </summary>
    /// <remarks>
    /// Split of responsibilities: authored, fixed-length UI motion (lever pull, popup in/out,
    /// win pulse, button breathing) lives in Animator clips that can be tweaked in the
    /// Animation window. Reel spinning is driven from code (<c>ReelView</c>) because its motion
    /// depends on runtime data: the RNG's target stop and the moment STOP is pressed.
    ///
    /// States are played directly with <c>Animator.Play</c>, so most controllers need no
    /// transitions or parameters.
    /// </remarks>
    internal sealed class AnimationAssets
    {
        private const string Folder = "Assets/Animations";

        private AnimationAssets()
        {
        }

        public AnimatorController Lever { get; private set; }

        public AnimatorController Popup { get; private set; }

        public AnimatorController SymbolCell { get; private set; }

        public AnimatorController SpinButton { get; private set; }

        public static AnimationAssets Create(GameArt art)
        {
            return new AnimationAssets
            {
                Lever = CreateLeverController(art),
                Popup = CreatePopupController(),
                SymbolCell = CreateSymbolCellController(),
                SpinButton = CreateSpinButtonController(),
            };
        }

        // ----------------------------------------------------------------- controllers

        /// <summary>Lever: sprite swap down and back up, then return to Idle automatically.</summary>
        private static AnimatorController CreateLeverController(GameArt art)
        {
            AnimationClip idle = SaveClip("LeverIdle", false, clip =>
                SetSpriteKeys(clip, "", (0f, art.LeverUp)));

            AnimationClip pull = SaveClip("LeverPull", false, clip =>
                SetSpriteKeys(clip, "", (0f, art.LeverDown), (0.3f, art.LeverUp), (0.34f, art.LeverUp)));

            AnimatorController controller = SaveController("Lever", ("Idle", idle), ("Pull", pull));
            AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;
            AnimatorState pullState = FindState(stateMachine, "Pull");
            AnimatorStateTransition backToIdle = pullState.AddTransition(FindState(stateMachine, "Idle"));
            backToIdle.hasExitTime = true;
            backToIdle.exitTime = 1f;
            backToIdle.duration = 0f;
            return controller;
        }

        /// <summary>Popups: fade the root CanvasGroup and pop the "Panel" child's scale.</summary>
        private static AnimatorController CreatePopupController()
        {
            AnimationClip hidden = SaveClip("PopupHidden", false, clip =>
            {
                SetCurve<CanvasGroup>(clip, "", "m_Alpha", (0f, 0f));
                SetScaleCurves(clip, "Panel", (0f, 0.85f));
            });

            AnimationClip show = SaveClip("PopupShow", false, clip =>
            {
                SetCurve<CanvasGroup>(clip, "", "m_Alpha", (0f, 0f), (0.16f, 1f));
                SetScaleCurves(clip, "Panel", (0f, 0.82f), (0.18f, 1.06f), (0.3f, 1f));
            });

            AnimationClip hide = SaveClip("PopupHide", false, clip =>
            {
                SetCurve<CanvasGroup>(clip, "", "m_Alpha", (0f, 1f), (0.15f, 0f));
                SetScaleCurves(clip, "Panel", (0f, 1f), (0.15f, 0.9f));
            });

            return SaveController("Popup", ("Hidden", hidden), ("Show", show), ("Hide", hide));
        }

        /// <summary>Symbol cells: looping pulse of the "Icon" and a breathing "Glow" behind it on wins.</summary>
        private static AnimatorController CreateSymbolCellController()
        {
            AnimationClip idle = SaveClip("SymbolIdle", false, clip =>
            {
                SetScaleCurves(clip, "Icon", (0f, 1f));
                SetCurve<Image>(clip, "Glow", "m_Color.a", (0f, 0f));
            });

            AnimationClip win = SaveClip("SymbolWin", true, clip =>
            {
                SetScaleCurves(clip, "Icon", (0f, 1f), (0.3f, 1.16f), (0.6f, 1f));
                SetCurve<Image>(clip, "Glow", "m_Color.a", (0f, 0.35f), (0.3f, 0.95f), (0.6f, 0.35f));
            });

            return SaveController("SymbolCell", ("Idle", idle), ("Win", win));
        }

        /// <summary>Spin button: slow "breathing" pulse while the machine is ready.</summary>
        private static AnimatorController CreateSpinButtonController()
        {
            AnimationClip idle = SaveClip("SpinButtonIdle", false, clip => SetScaleCurves(clip, "", (0f, 1f)));
            AnimationClip pulse = SaveClip("SpinButtonPulse", true, clip =>
                SetScaleCurves(clip, "", (0f, 1f), (0.7f, 1.05f), (1.4f, 1f)));

            return SaveController("SpinButton", ("Idle", idle), ("Pulse", pulse));
        }

        // ----------------------------------------------------------------- asset helpers

        /// <summary>
        /// Creates the clip, or clears and refills the existing one so its GUID (and every
        /// reference to it) survives a rebuild.
        /// </summary>
        private static AnimationClip SaveClip(string name, bool loop, Action<AnimationClip> fill)
        {
            string path = $"{Folder}/{name}.anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null)
            {
                clip = new AnimationClip { name = name };
                AssetDatabase.CreateAsset(clip, path);
            }
            else
            {
                clip.ClearCurves();
                foreach (EditorCurveBinding binding in AnimationUtility.GetObjectReferenceCurveBindings(clip))
                {
                    AnimationUtility.SetObjectReferenceCurve(clip, binding, null);
                }
            }

            clip.frameRate = 60f;
            fill(clip);

            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            EditorUtility.SetDirty(clip);
            return clip;
        }

        /// <summary>Creates or resets a controller whose first state is the default.</summary>
        private static AnimatorController SaveController(string name, params (string State, Motion Motion)[] states)
        {
            string path = $"{Folder}/{name}.controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (controller == null)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            }

            AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;
            foreach (ChildAnimatorState child in stateMachine.states.ToArray())
            {
                stateMachine.RemoveState(child.state);
            }

            for (int i = 0; i < states.Length; i++)
            {
                AnimatorState state = stateMachine.AddState(states[i].State, new Vector3(300f, 60f + i * 70f, 0f));
                state.motion = states[i].Motion;
                state.writeDefaultValues = true;
                if (i == 0)
                {
                    stateMachine.defaultState = state;
                }
            }

            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static AnimatorState FindState(AnimatorStateMachine stateMachine, string name)
        {
            return stateMachine.states.First(child => child.state.name == name).state;
        }

        private static void SetCurve<TComponent>(AnimationClip clip, string path, string property, params (float Time, float Value)[] keys)
        {
            EditorCurveBinding binding = EditorCurveBinding.FloatCurve(path, typeof(TComponent), property);
            AnimationUtility.SetEditorCurve(clip, binding, SmoothCurve(keys));
        }

        private static void SetScaleCurves(AnimationClip clip, string path, params (float Time, float Value)[] keys)
        {
            foreach (string axis in new[] { "x", "y", "z" })
            {
                // z stays at 1; animating it keeps the scale binding complete for the Animation window.
                (float, float)[] axisKeys = axis == "z" ? keys.Select(key => (key.Time, 1f)).ToArray() : keys;
                SetCurve<Transform>(clip, path, "m_LocalScale." + axis, axisKeys);
            }
        }

        private static void SetSpriteKeys(AnimationClip clip, string path, params (float Time, Sprite Sprite)[] keys)
        {
            EditorCurveBinding binding = EditorCurveBinding.PPtrCurve(path, typeof(Image), "m_Sprite");
            ObjectReferenceKeyframe[] frames = keys
                .Select(key => new ObjectReferenceKeyframe { time = key.Time, value = key.Sprite })
                .ToArray();
            AnimationUtility.SetObjectReferenceCurve(clip, binding, frames);
        }

        private static AnimationCurve SmoothCurve((float Time, float Value)[] keys)
        {
            var curve = new AnimationCurve(keys.Select(key => new Keyframe(key.Time, key.Value)).ToArray());
            for (int i = 0; i < curve.length; i++)
            {
                AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.ClampedAuto);
                AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.ClampedAuto);
            }

            return curve;
        }
    }
}
