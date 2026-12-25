using FFXIVClientStructs.FFXIV.Component.GUI;

namespace ChillCore.Automation;

// Ported subset of ECommons' ClickHelperExtensions (MIT, NightmareXIV).
// Clicks on things by sending the addon the same event that the button already has registered

public static unsafe class ClickHelper
{
    public static void ClickAddonButton(this ref AtkComponentButton target, AtkUnitBase* addon)
    {
        var btnRes = target.AtkComponentBase.OwnerNode->AtkResNode;
        var evt = btnRes.AtkEventManager.Event;
        addon->ReceiveEvent(evt->State.EventType, (int)evt->Param, evt);
    }

    public static void ClickAddonButton(this ref AtkCollisionNode target, AtkUnitBase* addon)
    {
        var btnRes = target.AtkResNode;
        var evt = btnRes.AtkEventManager.Event;
        while (evt->State.EventType != AtkEventType.MouseClick)
            evt = evt->NextEvent;
        addon->ReceiveEvent(evt->State.EventType, (int)evt->Param, btnRes.AtkEventManager.Event);
    }

    public static void ClickRadioButton(this ref AtkComponentRadioButton target, AtkUnitBase* addon)
    {
        var btnRes = target.OwnerNode->AtkResNode;
        var evt = btnRes.AtkEventManager.Event;
        addon->ReceiveEvent(evt->State.EventType, (int)evt->Param, evt);
    }

    public static void ClickCheckBox(this ref AtkComponentCheckBox target, AtkUnitBase* addon)
    {
        var btnRes = target.OwnerNode->AtkResNode;
        var evt = btnRes.AtkEventManager.Event;
        var data = stackalloc AtkEventData[1];
        addon->ReceiveEvent(evt->State.EventType, (int)evt->Param, evt, data);
    }
}
