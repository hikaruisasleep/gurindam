using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class PlayerWeaponAttachmentTests
{
    private readonly List<Object> createdObjects = new List<Object>();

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

    private GameObject CreateTestObject(string name)
    {
        GameObject go = new GameObject(name);
        createdObjects.Add(go);
        return go;
    }

    [Test]
    public void Initialize_HidesWeaponByDefault_WhenHideWhenIdleIsTrue()
    {
        GameObject playerGo = CreateTestObject("TestPlayer");
        PlayerAnimatorController animCtrl = playerGo.AddComponent<PlayerAnimatorController>();
        GameObject handSocket = CreateTestObject("RightHand");
        handSocket.transform.SetParent(playerGo.transform, false);
        GameObject pen = CreateTestObject("FeatherPen");

        PlayerWeaponAttachment attachment = playerGo.AddComponent<PlayerWeaponAttachment>();
        attachment.ConfigureForTest(animCtrl, handSocket.transform, pen, hideIdle: true);
        attachment.Initialize();

        Assert.IsFalse(pen.activeSelf);
        Assert.IsFalse(attachment.IsEquippedInHand);
    }

    [Test]
    public void MeleeAttackStartAndEnd_EquipsWeaponToHandWithOffsets_AndHidesOnEnd()
    {
        GameObject playerGo = CreateTestObject("TestPlayer");
        PlayerAnimatorController animCtrl = playerGo.AddComponent<PlayerAnimatorController>();
        GameObject handSocket = CreateTestObject("RightHand");
        handSocket.transform.SetParent(playerGo.transform, false);
        GameObject pen = CreateTestObject("FeatherPen");

        PlayerWeaponAttachment attachment = playerGo.AddComponent<PlayerWeaponAttachment>();
        attachment.ConfigureForTest(animCtrl, handSocket.transform, pen, hideIdle: true);
        attachment.SetGripOffsets(new Vector3(0.1f, -0.05f, 0.2f), new Vector3(15f, 90f, 0f), new Vector3(1.2f, 1.2f, 1.2f));
        attachment.Initialize();

        animCtrl.StartMeleeStage(1);

        Assert.IsTrue(pen.activeSelf);
        Assert.IsTrue(attachment.IsEquippedInHand);
        Assert.AreSame(handSocket.transform, pen.transform.parent);
        Assert.AreEqual(new Vector3(0.1f, -0.05f, 0.2f), pen.transform.localPosition);
        Assert.AreEqual(new Vector3(1.2f, 1.2f, 1.2f), pen.transform.localScale);

        animCtrl.EndMeleeAttack();

        Assert.IsFalse(pen.activeSelf);
        Assert.IsFalse(attachment.IsEquippedInHand);
    }

    [Test]
    public void UnequipToIdle_MovesWeaponToHolsterSocket_WhenHideWhenIdleIsFalse()
    {
        GameObject playerGo = CreateTestObject("TestPlayer");
        PlayerAnimatorController animCtrl = playerGo.AddComponent<PlayerAnimatorController>();
        GameObject handSocket = CreateTestObject("RightHand");
        handSocket.transform.SetParent(playerGo.transform, false);
        GameObject holsterSocket = CreateTestObject("BackHolster");
        holsterSocket.transform.SetParent(playerGo.transform, false);
        GameObject pen = CreateTestObject("FeatherPen");

        PlayerWeaponAttachment attachment = playerGo.AddComponent<PlayerWeaponAttachment>();
        attachment.ConfigureForTest(animCtrl, handSocket.transform, pen, hideIdle: false, holster: holsterSocket.transform);
        attachment.SetHolsterOffsets(new Vector3(-0.2f, 0.3f, -0.1f), Vector3.zero, Vector3.one);
        attachment.Initialize();

        Assert.IsTrue(pen.activeSelf);
        Assert.AreSame(holsterSocket.transform, pen.transform.parent);
        Assert.AreEqual(new Vector3(-0.2f, 0.3f, -0.1f), pen.transform.localPosition);

        animCtrl.StartMeleeStage(1);
        Assert.AreSame(handSocket.transform, pen.transform.parent);
        Assert.IsTrue(attachment.IsEquippedInHand);

        animCtrl.EndMeleeAttack();
        Assert.AreSame(holsterSocket.transform, pen.transform.parent);
        Assert.IsTrue(pen.activeSelf);
        Assert.IsFalse(attachment.IsEquippedInHand);
    }

    [Test]
    public void FallbackBoneSearch_FindsGenericRigHandBone_WhenNoExplicitSocketAssigned()
    {
        GameObject playerGo = CreateTestObject("TestPlayer");
        PlayerAnimatorController animCtrl = playerGo.AddComponent<PlayerAnimatorController>();
        GameObject spine = CreateTestObject("Spine");
        spine.transform.SetParent(playerGo.transform, false);
        GameObject arm = CreateTestObject("UpperArm_R");
        arm.transform.SetParent(spine.transform, false);
        GameObject handBone = CreateTestObject("mixamorig:RightHand");
        handBone.transform.SetParent(arm.transform, false);
        GameObject pen = CreateTestObject("FeatherPen");

        PlayerWeaponAttachment attachment = playerGo.AddComponent<PlayerWeaponAttachment>();
        attachment.ConfigureForTest(animCtrl, null, pen, hideIdle: true);
        attachment.Initialize();

        Assert.AreSame(handBone.transform, attachment.ResolvedHandSocket);
        animCtrl.StartMeleeStage(2);
        Assert.AreSame(handBone.transform, pen.transform.parent);
    }

    [Test]
    public void HideImmediate_HidesEquippedWeapon_OnDeath()
    {
        GameObject playerGo = CreateTestObject("TestPlayer");
        PlayerAnimatorController animCtrl = playerGo.AddComponent<PlayerAnimatorController>();
        GameObject handSocket = CreateTestObject("RightHand");
        handSocket.transform.SetParent(playerGo.transform, false);
        GameObject pen = CreateTestObject("FeatherPen");

        PlayerWeaponAttachment attachment = playerGo.AddComponent<PlayerWeaponAttachment>();
        attachment.ConfigureForTest(animCtrl, handSocket.transform, pen, hideIdle: false, holster: playerGo.transform);
        attachment.Initialize();

        animCtrl.StartMeleeStage(1);
        Assert.IsTrue(pen.activeSelf);

        attachment.HideImmediate();

        Assert.IsFalse(pen.activeSelf);
        Assert.IsFalse(attachment.IsEquippedInHand);
    }

    [Test]
    public void ChargingAttack_EquipsAndUnequipsWeapon_WhenShowDuringChargedAttackEnabled()
    {
        GameObject playerGo = CreateTestObject("TestPlayer");
        PlayerAnimatorController animCtrl = playerGo.AddComponent<PlayerAnimatorController>();
        GameObject handSocket = CreateTestObject("RightHand");
        handSocket.transform.SetParent(playerGo.transform, false);
        GameObject pen = CreateTestObject("FeatherPen");

        PlayerWeaponAttachment attachment = playerGo.AddComponent<PlayerWeaponAttachment>();
        attachment.ConfigureForTest(animCtrl, handSocket.transform, pen, hideIdle: true, holster: null, showOnCharge: true);
        attachment.Initialize();

        Assert.IsFalse(pen.activeSelf);

        animCtrl.StartChargingAttack();
        Assert.IsTrue(pen.activeSelf);
        Assert.IsTrue(attachment.IsEquippedInHand);

        animCtrl.StopChargingAttack();
        Assert.IsFalse(pen.activeSelf);
        Assert.IsFalse(attachment.IsEquippedInHand);
    }
}
