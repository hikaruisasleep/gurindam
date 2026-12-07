using System.Collections.Generic;
using Gurindam.VFX;
using NUnit.Framework;
using UnityEngine;

public class SlashRibbonVfxTests
{
    private readonly List<Object> createdObjects = new List<Object>();
    private static readonly int ProgressId = Shader.PropertyToID("_Progress");
    private static readonly int HdrMultiplierId = Shader.PropertyToID("_HdrMultiplier");

    [TearDown]
    public void TearDown()
    {
        for (int i = createdObjects.Count - 1; i >= 0; i--)
        {
            if (createdObjects[i] != null)
            {
                Object.DestroyImmediate(createdObjects[i]);
            }
        }
        createdObjects.Clear();
    }

    private SlashRibbonController CreateTestRibbonPrefab(string name, float duration = 0.25f)
    {
        GameObject root = new GameObject(name);
        createdObjects.Add(root);

        GameObject child = new GameObject("RibbonMesh");
        child.transform.SetParent(root.transform, false);
        MeshFilter mf = child.AddComponent<MeshFilter>();
        Mesh mesh = new Mesh();
        createdObjects.Add(mesh);
        mf.sharedMesh = mesh;
        MeshRenderer mr = child.AddComponent<MeshRenderer>();

        SlashRibbonController controller = root.AddComponent<SlashRibbonController>();
        controller.ConfigureReferences(mr, null, duration);
        root.SetActive(false);
        return controller;
    }

    [Test]
    public void SlashRibbonController_Trigger_UpdatesPropertyBlock_AndDeactivatesOnCompletion()
    {
        SlashRibbonController controller = CreateTestRibbonPrefab("TestRibbon", 0.25f);
        MeshRenderer mr = controller.GetComponentInChildren<MeshRenderer>(true);
        MaterialPropertyBlock readBack = new MaterialPropertyBlock();

        controller.Trigger(new Vector3(1f, 2f, 3f), Quaternion.identity, 1.5f, 1.8f);

        Assert.IsTrue(controller.gameObject.activeSelf);
        Assert.IsTrue(controller.IsPlaying);
        Assert.AreEqual(new Vector3(1f, 2f, 3f), controller.transform.position);
        Assert.AreEqual(Vector3.one * 1.5f, controller.transform.localScale);

        mr.GetPropertyBlock(readBack);
        Assert.AreEqual(0f, readBack.GetFloat(ProgressId), 0.001f);
        Assert.AreEqual(1.8f, readBack.GetFloat(HdrMultiplierId), 0.001f);

        controller.TickPlayback(0.125f);
        Assert.IsTrue(controller.gameObject.activeSelf);
        Assert.IsTrue(controller.IsPlaying);

        mr.GetPropertyBlock(readBack);
        Assert.Greater(readBack.GetFloat(ProgressId), 0.1f);

        controller.TickPlayback(0.2f);
        Assert.IsFalse(controller.IsPlaying);
        Assert.IsFalse(controller.gameObject.activeSelf);
    }

    [Test]
    public void SlashVFXPool_ConcurrentOverlappingSlashes_AnimateIndependently()
    {
        SlashRibbonController prefab = CreateTestRibbonPrefab("ConcurrentPrefab", 0.4f);

        GameObject poolObj = new GameObject("TestPool");
        createdObjects.Add(poolObj);
        SlashVFXPool pool = poolObj.AddComponent<SlashVFXPool>();
        pool.ConfigureEntries(new[]
        {
            new SlashVFXPool.PoolEntry
            {
                type = SlashType.Horizontal,
                prefab = prefab,
                prewarmCount = 3
            }
        });
        pool.InitializePool();

        GameObject anchorObj = new GameObject("Anchor");
        createdObjects.Add(anchorObj);

        SlashRibbonController first = pool.SpawnSlash(SlashType.Horizontal, anchorObj.transform, false, 1f, 1.0f);
        createdObjects.Add(first.gameObject);
        first.TickPlayback(0.2f);
        float firstProgressAfterStep = first.CurrentProgress;

        SlashRibbonController second = pool.SpawnSlash(SlashType.Horizontal, anchorObj.transform, false, 1.2f, 1.5f);
        createdObjects.Add(second.gameObject);

        Assert.AreNotSame(first, second);
        Assert.IsTrue(first.gameObject.activeSelf);
        Assert.IsTrue(second.gameObject.activeSelf);
        Assert.AreEqual(firstProgressAfterStep, first.CurrentProgress, 0.0001f);
        Assert.AreEqual(0f, second.CurrentProgress, 0.0001f);

        MaterialPropertyBlock block1 = new MaterialPropertyBlock();
        MaterialPropertyBlock block2 = new MaterialPropertyBlock();
        first.GetComponentInChildren<MeshRenderer>(true).GetPropertyBlock(block1);
        second.GetComponentInChildren<MeshRenderer>(true).GetPropertyBlock(block2);
        Assert.AreEqual(firstProgressAfterStep, block1.GetFloat(ProgressId), 0.001f);
        Assert.AreEqual(0f, block2.GetFloat(ProgressId), 0.001f);
    }

    [Test]
    public void SlashVFXPool_Exhaustion_RecyclesWithoutAllocatingOrThrowing()
    {
        SlashRibbonController prefab = CreateTestRibbonPrefab("ExhaustPrefab", 0.4f);

        GameObject poolObj = new GameObject("TestExhaustPool");
        createdObjects.Add(poolObj);
        SlashVFXPool pool = poolObj.AddComponent<SlashVFXPool>();
        pool.ConfigureEntries(new[]
        {
            new SlashVFXPool.PoolEntry
            {
                type = SlashType.Finisher,
                prefab = prefab,
                prewarmCount = 2
            }
        });
        pool.InitializePool();

        SlashRibbonController a = pool.SpawnSlash(SlashType.Finisher, null, false);
        SlashRibbonController b = pool.SpawnSlash(SlashType.Finisher, null, false);
        createdObjects.Add(a.gameObject);
        createdObjects.Add(b.gameObject);

        a.TickPlayback(0.25f);
        SlashRibbonController recycled = pool.SpawnSlash(SlashType.Finisher, null, false);

        Assert.AreSame(a, recycled);
        Assert.AreEqual(0f, recycled.CurrentProgress, 0.0001f);
        Assert.IsTrue(recycled.gameObject.activeSelf);
    }
}
