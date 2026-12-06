using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Gurindam.Tests.EditMode
{
    public class EnemySpawnerTests
    {
        [Test]
        public void SpawnPatternCalculator_AllPatterns_RespectMinRadiusAndProduceFiniteOffsets()
        {
            SpawnPattern[] patterns = (SpawnPattern[])System.Enum.GetValues(typeof(SpawnPattern));
            float minRadius = 4f;

            foreach (SpawnPattern pattern in patterns)
            {
                int total = 6;
                for (int i = 0; i < total; i++)
                {
                    Vector3 offset = SpawnPatternCalculator.CalculateOffset(
                        pattern,
                        i,
                        total,
                        Vector3.forward,
                        8f,
                        120f,
                        4f,
                        minRadius,
                        42);

                    Assert.IsFalse(float.IsNaN(offset.x) || float.IsNaN(offset.y) || float.IsNaN(offset.z), $"NaN in {pattern}");
                    Assert.GreaterOrEqual(offset.magnitude, minRadius - 0.01f, $"Radius too small in {pattern}");
                }
            }
        }

        [Test]
        public void SpawnPatternCalculator_Pincer_PlacesOpposingFlanks()
        {
            Vector3 p0 = SpawnPatternCalculator.CalculateOffset(SpawnPattern.Pincer, 0, 4, Vector3.forward, 8f, 120f, 4f, 4f);
            Vector3 p1 = SpawnPatternCalculator.CalculateOffset(SpawnPattern.Pincer, 1, 4, Vector3.forward, 8f, 120f, 4f, 4f);

            Assert.Less(Vector3.Dot(p0.normalized, p1.normalized), 0f, "Pincer flanks should oppose each other");
        }

        [Test]
        public void SpawnPatternCalculator_Perimeter_ExceedsBaseCircleRadius()
        {
            Vector3 p = SpawnPatternCalculator.CalculateOffset(SpawnPattern.Perimeter, 0, 4, Vector3.forward, 8f, 120f, 4f, 4f);
            Assert.Greater(p.magnitude, 9f);
        }

        [Test]
        public void SpawnPatternCalculator_ResolveOverlap_SeparatesCoincidentPoints()
        {
            var existing = new List<Vector3> { new Vector3(5f, 0f, 0f) };
            Vector3 adjusted = SpawnPatternCalculator.ResolveOverlap(
                new Vector3(5f, 0f, 0f),
                existing,
                1.5f,
                Vector3.zero,
                4f);

            Assert.GreaterOrEqual(Vector3.Distance(adjusted, existing[0]), 1.49f);
            Assert.GreaterOrEqual(adjusted.magnitude, 3.99f);
        }

        [Test]
        public void Wave_GetEffectiveEntries_SupportsLegacyAndMixedCompositions()
        {
            var dummyPrefabA = new GameObject("DummyA");
            var dummyPrefabB = new GameObject("DummyB");

            try
            {
                var legacyWave = new Wave
                {
                    enemyPrefab = dummyPrefabA,
                    enemyCount = 4,
                    pattern = SpawnPattern.Arc
                };

                var legacyEntries = legacyWave.GetEffectiveEntries();
                Assert.AreEqual(1, legacyEntries.Count);
                Assert.AreEqual(4, legacyWave.GetTotalEnemyCount());
                Assert.AreSame(dummyPrefabA, legacyEntries[0].enemyPrefab);

                var mixedWave = new Wave
                {
                    entries = new List<WaveSpawnEntry>
                    {
                        new WaveSpawnEntry { enemyPrefab = dummyPrefabA, count = 3 },
                        new WaveSpawnEntry { enemyPrefab = dummyPrefabB, count = 2, overridePattern = true, pattern = SpawnPattern.Pincer }
                    }
                };

                var mixedEntries = mixedWave.GetEffectiveEntries();
                Assert.AreEqual(2, mixedEntries.Count);
                Assert.AreEqual(5, mixedWave.GetTotalEnemyCount());
            }
            finally
            {
                Object.DestroyImmediate(dummyPrefabA);
                Object.DestroyImmediate(dummyPrefabB);
            }
        }
    }
}
