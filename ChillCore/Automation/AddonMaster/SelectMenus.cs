using ChillCore.Services;
using Dalamud.Game.Text.SeStringHandling;
using Dalamud.Memory;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Component.GUI;
using FFXIVClientStructs.Interop;
using System.Collections.Generic;

namespace ChillCore.Automation;

// Ported from ECommons (MIT, NightmareXIV): SelectYesno, SelectString, SelectIconString, Talk

public partial class AddonMaster
{
    public unsafe class SelectYesno : AddonMasterBase<AddonSelectYesno>
    {
        public SelectYesno(nint addon) : base(addon) { }
        public SelectYesno(void* addon) : base(addon) { }

        /// <summary>If it's a button you need to hold, then don't click it</summary>
        public bool RespectHoldButtons { get; set; } = false;
        /// <summary>If the Yes button is disabled, then don't force it to be enabled</summary>
        public bool RespectDisabledButtons { get; set; } = false;

        public SeString SeString => GenericHelpers.ReadSeString(&Addon->PromptText->NodeText);
        public SeString SeStringNullTerminated => MemoryHelper.ReadSeStringNullTerminated((nint)Addon->AtkValues[0].String.Value);
        public string Text => SeString.TextValue;
        public int ButtonsVisible => Enumerable.Range(1, 3).Count(x => Addon->AtkValues[x].Type.EqualsAny(AtkValueType.String, AtkValueType.ConstString, AtkValueType.ManagedString, AtkValueType.WideString));

        public AtkComponentButton* ThirdButton => Addon->GetComponentButtonById(14);

        public override string AddonDescription { get; } = "Yes or No selection menu";

        public void Yes()
        {
            if (!RespectDisabledButtons && Addon->YesButton != null && !Addon->YesButton->IsEnabled)
            {
                Svc.Log.Debug($"{nameof(AddonSelectYesno)}: Force enabling yes button");
                var flagsPtr = (ushort*)&Addon->YesButton->AtkComponentBase.OwnerNode->AtkResNode.NodeFlags;
                *flagsPtr ^= 1 << 5;
            }
            ClickButtonIfEnabled(Addon->YesButton, RespectHoldButtons);
        }

        /// <summary>This is ALWAYS the second button. So if there's 3 of them, this might be something else (like "Wait")</summary>
        public void No() => ClickButtonIfEnabled(Addon->NoButton, RespectHoldButtons);
        public void Third() => ClickButtonIfEnabled(ThirdButton, RespectHoldButtons);
    }

    public unsafe class SelectString : AddonMasterBase<AddonSelectString>
    {
        public SelectString(nint addon) : base(addon) { }
        public SelectString(void* addon) : base(addon) { }

        public int EntryCount => Addon->PopupMenu.PopupMenu.EntryCount;
        public SeString SeString => GenericHelpers.ReadSeString(&Base->GetTextNodeById(2)->NodeText);
        public string Text => SeString.TextValue;

        public AtkComponentList* ListComponent => Addon->GetComponentListById(3);
        public List<Pointer<AtkComponentListItemRenderer>> ListItems => GetListItems(ListComponent);

        public Entry[] Entries
        {
            get
            {
                var ret = new Entry[EntryCount];
                for (var i = 0; i < ret.Length; i++)
                    ret[i] = new(this, Addon, i);
                return ret;
            }
        }

        public override string AddonDescription { get; } = "Selection menu";

        public struct Entry(SelectString am, AddonSelectString* addon, int index)
        {
            private readonly AddonSelectString* Addon = addon;
            public int Index { get; init; } = index;

            public readonly AtkTextNode* TextNode => am.ListItems[Index].Value->ButtonTextNode;
            public readonly SeString SeString => MemoryHelper.ReadSeStringNullTerminated((nint)Addon->PopupMenu.PopupMenu.EntryNames[Index].Value);
            public readonly string Text => SeString.TextValue;

            public readonly void Select() => Callback.Fire((AtkUnitBase*)Addon, true, Index);

            public override readonly string ToString() => $"AddonMaster.SelectString.Entry [Text=\"{Text}\", Index={Index}]";
        }
    }

    public unsafe class SelectIconString : AddonMasterBase<AddonSelectIconString>
    {
        public SelectIconString(nint addon) : base(addon) { }
        public SelectIconString(void* addon) : base(addon) { }

        public int EntryCount => Addon->PopupMenu.PopupMenu.EntryCount;
        public AtkComponentList* ListComponent => Addon->GetComponentListById(3);
        public List<Pointer<AtkComponentListItemRenderer>> ListItems => GetListItems(ListComponent);

        public Entry[] Entries
        {
            get
            {
                var ret = new Entry[EntryCount];
                for (var i = 0; i < ret.Length; i++)
                    ret[i] = new(this, Addon, i);
                return ret;
            }
        }

        public override string AddonDescription { get; } = "List selection menu with icons";

        public struct Entry(SelectIconString am, AddonSelectIconString* addon, int index)
        {
            private readonly AddonSelectIconString* Addon = addon;
            public int Index { get; init; } = index;

            public readonly AtkTextNode* TextNode => am.ListItems[Index].Value->ButtonTextNode;
            public readonly SeString SeString => MemoryHelper.ReadSeStringNullTerminated((nint)Addon->PopupMenu.PopupMenu.EntryNames[Index].Value);
            public readonly string Text => SeString.TextValue;

            public readonly void Select() => Callback.Fire((AtkUnitBase*)Addon, true, Index);

            public override readonly string ToString() => $"AddonMaster.SelectIconString.Entry [Text=\"{Text}\", Index={Index}]";
        }
    }

    public unsafe class Talk : AddonMasterBase<AddonTalk>
    {
        public Talk(nint addon) : base(addon) { }
        public Talk(void* addon) : base(addon) { }

        public override string AddonDescription { get; } = "Subtitle box";

        /// <summary>Moves the dialogue along, same as if you clicked on the box</summary>
        public void Click()
        {
            var evt = stackalloc AtkEvent[1] { CreateAtkEvent(132) };
            var data = stackalloc AtkEventData[1];
            for (var i = 0; i < sizeof(AtkEventData); i++)
                ((byte*)data)[i] = 0;
            Base->ReceiveEvent(AtkEventType.MouseDown, 0, evt, data);
            Base->ReceiveEvent(AtkEventType.MouseClick, 0, evt, data);
            Base->ReceiveEvent(AtkEventType.MouseUp, 0, evt, data);
        }
    }

    private static unsafe List<Pointer<AtkComponentListItemRenderer>> GetListItems(AtkComponentList* list)
    {
        List<Pointer<AtkComponentListItemRenderer>> items = [];
        if (list == null) return items;
        for (var i = 0; i < list->GetItemCount(); i++)
        {
            var item = list->GetItemRenderer(i);
            if (item != null)
                items.Add(item);
        }
        return items;
    }
}
