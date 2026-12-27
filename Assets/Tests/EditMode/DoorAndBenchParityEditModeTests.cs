using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Lumenfall.Tests.EditMode
{
    public class DoorAndBenchParityEditModeTests
    {
        private static readonly (string name, float fps, bool loop, int frameCount, string expectedSheet)[] ExpectedClips =
        {
            ("playerExitDoorToIdle", 12f, false, 7, "203-exit-door-to-idle"),
            ("playerSit", 10f, false, 3, "039-sit"),
            ("playerSitIdle", 6f, true, 1, "194-sit-idle"),
            ("playerSitFallAsleep", 12f, false, 2, "058-sit-fall-asleep"),
            ("playerSitAsleep", 30f, true, 1, "058-sit-fall-asleep"),
            ("playerSitWakeToSit", 12f, false, 9, "077-wake-to-sit"),
            ("playerSitGetOff", 12f, false, 5, "043-get-off"),
            ("playerSitWake", 12f, false, 14, "042-wake"),
        };

        [Test]
        public void DoorAndBenchClips_MatchExportAltFpsLoopFrameCountAndNumericOrder()
        {
            foreach (var (name, fps, loop, frameCount, expectedSheet) in ExpectedClips)
            {
                string path = $"Assets/Animations/Player/{name}.anim";
                AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                Assert.IsNotNull(clip, $"Missing clip '{path}'.");
                Assert.AreEqual(fps, clip.frameRate, 0.01f, $"Unexpected frameRate on '{name}'.");
                Assert.AreEqual(loop, clip.isLooping, $"Unexpected isLooping on '{name}'.");

                var bindings = AnimationUtility.GetObjectReferenceCurveBindings(clip);
                Assert.IsNotEmpty(bindings, $"Clip '{name}' has no sprite keyframes.");
                var keys = AnimationUtility.GetObjectReferenceCurve(clip, bindings[0]);
                Assert.AreEqual(frameCount, keys.Length, $"Unexpected frame count on '{name}'.");

                int prevIndex = -1;
                for (int i = 0; i < keys.Length; i++)
                {
                    Sprite sp = keys[i].value as Sprite;
                    Assert.IsNotNull(sp, $"Frame {i} of '{name}' is null.");
                    StringAssert.StartsWith(expectedSheet, sp.name, $"Frame {i} of '{name}' must reference '{expectedSheet}'.");

                    Match m = Regex.Match(sp.name, @"_(\d+)$");
                    Assert.IsTrue(m.Success, $"Sprite '{sp.name}' missing numeric suffix.");
                    int idx = int.Parse(m.Groups[1].Value);
                    Assert.Greater(idx, prevIndex, $"Frame {i} ('{sp.name}') of '{name}' is out of numeric order (prev={prevIndex}).");
                    prevIndex = idx;
                }
            }
        }

        [Test]
        public void SitAsleep_UsesSitFallAsleepFinalFrame_ToPrevent5PxVerticalPop()
        {
            var asleepClip = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Animations/Player/playerSitAsleep.anim");
            Assert.IsNotNull(asleepClip);
            var bindings = AnimationUtility.GetObjectReferenceCurveBindings(asleepClip);
            var keys = AnimationUtility.GetObjectReferenceCurve(asleepClip, bindings[0]);
            Assert.AreEqual(1, keys.Length);
            Assert.AreEqual("058-sit-fall-asleep_1", (keys[0].value as Sprite)?.name);
        }

        [Test]
        public void PlayerController_HasDoorAndBenchParametersStatesAndEntryTransitions()
        {
            var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Animations/AnimatorControllers/Player.controller");
            Assert.IsNotNull(ctrl, "Missing Player.controller");

            var paramNames = ctrl.parameters.Select(p => p.name).ToHashSet();
            foreach (string p in new[] { "exitDoor", "sitWakeToSit", "sitGetOff", "sit", "sitIdle", "sitFallAsleep", "sitAsleep" })
            {
                Assert.IsTrue(paramNames.Contains(p), $"Player.controller missing parameter '{p}'.");
            }

            var sm = ctrl.layers[0].stateMachine;
            var stateNames = sm.states.Select(s => s.state.name).ToHashSet();
            foreach (string st in new[] { "playerExitDoorToIdle", "playerSitWakeToSit", "playerSitGetOff", "playerSit", "playerSitIdle", "playerSitFallAsleep", "playerSitAsleep" })
            {
                Assert.IsTrue(stateNames.Contains(st), $"Player.controller missing state '{st}'.");
            }

            var entryDestNames = sm.entryTransitions
                .Where(t => t.destinationState != null)
                .Select(t => t.destinationState.name)
                .ToList();
            foreach (string st in new[] { "playerExitDoorToIdle", "playerSitWakeToSit", "playerSitGetOff", "playerSitFallAsleep", "playerSitAsleep" })
            {
                Assert.AreEqual(1, entryDestNames.Count(n => n == st), $"Expected exactly 1 EntryTransition to '{st}'.");
            }
        }
    }
}
