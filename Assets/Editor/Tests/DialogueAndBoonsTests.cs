using System;
using System.Collections.Generic;
using System.IO;
using Gurindam.Boons;
using Gurindam.Dialogue;
using Gurindam.SaveSystem;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Gurindam.Tests.EditMode
{
    public class DialogueAndBoonsTests
    {
        private readonly List<UnityEngine.Object> createdObjects = new List<UnityEngine.Object>();
        private readonly List<string> createdProfileIds = new List<string>();

        [TearDown]
        public void TearDown()
        {
            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                if (createdObjects[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(createdObjects[i]);
                }
            }
            createdObjects.Clear();

            for (int i = 0; i < createdProfileIds.Count; i++)
            {
                SaveProfileStorage.Delete(createdProfileIds[i]);
            }
            createdProfileIds.Clear();
        }

        private T Track<T>(T obj) where T : UnityEngine.Object
        {
            if (obj != null) createdObjects.Add(obj);
            return obj;
        }

        [Test]
        public void SaveProfileData_DialogueAndPrincessRoutes_RoundTripCorrectly()
        {
            string id = "route_test_" + Guid.NewGuid().ToString("N");
            createdProfileIds.Add(id);

            var profile = new SaveProfileData
            {
                profileId = id,
                profileName = "Scholar"
            };

            Assert.IsFalse(profile.HasSeenDialogue("seq_intro"));
            Assert.IsTrue(profile.MarkDialogueSeen("seq_intro"));
            Assert.IsFalse(profile.MarkDialogueSeen("seq_intro"));
            Assert.IsTrue(profile.HasSeenDialogue("seq_intro"));

            Assert.AreEqual(0, profile.GetPrincessRouteCount("MayangSari"));
            Assert.AreEqual(1, profile.IncrementPrincessRoute("MayangSari"));
            Assert.AreEqual(2, profile.IncrementPrincessRoute("MayangSari"));
            Assert.AreEqual(2, profile.GetPrincessRouteCount("MayangSari"));

            Assert.IsTrue(SaveProfileStorage.Save(profile));
            Assert.IsTrue(SaveProfileStorage.TryLoad(id, out SaveProfileData loaded));
            Assert.IsTrue(loaded.HasSeenDialogue("seq_intro"));
            Assert.AreEqual(2, loaded.GetPrincessRouteCount("MayangSari"));
        }

        [Test]
        public void BoonManager_ComputeRouteTier_AndGrantBoon_TracksStacksAndRoutes()
        {
            Assert.AreEqual(0, BoonManager.ComputeRouteTier(0));
            Assert.AreEqual(1, BoonManager.ComputeRouteTier(1));
            Assert.AreEqual(1, BoonManager.ComputeRouteTier(2));
            Assert.AreEqual(2, BoonManager.ComputeRouteTier(3));
            Assert.AreEqual(2, BoonManager.ComputeRouteTier(4));
            Assert.AreEqual(3, BoonManager.ComputeRouteTier(5));

            var go = Track(new GameObject("BoonManagerTest"));
            var manager = go.AddComponent<BoonManager>();

            var boon = Track(ScriptableObject.CreateInstance<BoonDefinition>());
            var so = new SerializedObject(boon);
            so.FindProperty("princess").enumValueIndex = (int)BoonPrincess.MayangSari;
            so.FindProperty("boonId").enumValueIndex = 0; // Mayang_MaxHealth
            so.FindProperty("baseValue").floatValue = 25f;
            so.FindProperty("perStackValue").floatValue = 15f;
            so.ApplyModifiedProperties();

            int routeEventCount = 0;
            manager.OnRouteAdvanced += (_, count) => routeEventCount = count;

            manager.GrantBoon(boon);
            manager.GrantBoon(boon);

            Assert.AreEqual(2, manager.GetStacks(BoonId.Mayang_MaxHealth));
            Assert.AreEqual(2, manager.GetPrincessRunCount(BoonPrincess.MayangSari));
            Assert.AreEqual(2, routeEventCount);

            manager.ClearRunBoons();
            Assert.AreEqual(0, manager.GetStacks(BoonId.Mayang_MaxHealth));
            Assert.AreEqual(0, manager.GetPrincessRunCount(BoonPrincess.MayangSari));
        }

        [Test]
        public void BoonDefinition_GetScaledValue_AppliesRarityMultiplier()
        {
            var boon = Track(ScriptableObject.CreateInstance<BoonDefinition>());
            var so = new SerializedObject(boon);
            so.FindProperty("baseValue").floatValue = 10f;
            so.FindProperty("perStackValue").floatValue = 5f;
            so.ApplyModifiedProperties();

            Assert.AreEqual(10f, boon.GetScaledValue(1, BoonRarity.Common), 0.001f);
            Assert.AreEqual(12.5f, boon.GetScaledValue(1, BoonRarity.Rare), 0.001f);
            Assert.AreEqual(22.5f, boon.GetScaledValue(2, BoonRarity.Epic), 0.001f);
            Assert.AreEqual(30f, boon.GetScaledValue(2, BoonRarity.Heroic), 0.001f);
        }

        [Test]
        public void DialogueSequenceSelector_RespectsPlayOnceAndMinRouteCount()
        {
            DialogueSequence MakeSeq(string id, int minRoute, bool playOnce)
            {
                var seq = Track(ScriptableObject.CreateInstance<DialogueSequence>());
                var so = new SerializedObject(seq);
                so.FindProperty("sequenceId").stringValue = id;
                so.FindProperty("minRouteCount").intValue = minRoute;
                so.FindProperty("playOnce").boolValue = playOnce;
                var linesProp = so.FindProperty("lines");
                linesProp.arraySize = 1;
                linesProp.GetArrayElementAtIndex(0).FindPropertyRelative("text").stringValue = "Line " + id;
                so.ApplyModifiedProperties();
                return seq;
            }

            var intro = MakeSeq("intro", 0, true);
            var route1 = MakeSeq("route1", 1, false);
            var route3 = MakeSeq("route3", 3, true);
            var pool = new List<DialogueSequence> { intro, route1, route3 };
            var seen = new HashSet<string>();

            // First encounter at routeCount 0 -> intro
            var pick0 = DialogueSequenceSelector.SelectBestSequence(pool, 0, seen.Contains);
            Assert.AreSame(intro, pick0);

            // Intro seen, routeCount 1 -> route1
            seen.Add("intro");
            var pick1 = DialogueSequenceSelector.SelectBestSequence(pool, 1, seen.Contains);
            Assert.AreSame(route1, pick1);

            // RouteCount 3, route1 seen, route3 unseen -> prefers unseen route3
            seen.Add("route1");
            var pick3 = DialogueSequenceSelector.SelectBestSequence(pool, 3, seen.Contains);
            Assert.AreSame(route3, pick3);

            // Route3 seen (playOnce) -> falls back to repeatable route1
            seen.Add("route3");
            var pickFallback = DialogueSequenceSelector.SelectBestSequence(pool, 3, seen.Contains);
            Assert.AreSame(route1, pickFallback);
        }
    }
}
