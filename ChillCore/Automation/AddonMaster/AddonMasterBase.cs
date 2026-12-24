using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Component.GUI;

namespace ChillCore.Automation;

// Ported from ECommons (MIT, NightmareXIV).
//
// AddonMaster = a typed wrapper around an addon pointer with friendly methods (Yes(), Entries[i].Select(), etc.)
// To add one:
//  - Inherit AddonMasterBase<TAddonStruct> (or AddonMasterBase for plain AtkUnitBase)
//  - Name the class exactly like the addon, so TryGetAddonMaster<T>() can find it by name
//  - Nest it inside `partial class AddonMaster`
//  - Implement both the nint and void* constructors

/// <summary>Container for all the AddonMaster implementations. Use <c>AddonMaster.SelectYesno</c>, etc.</summary>
public partial class AddonMaster
{
    private AddonMaster() { }
}

public abstract unsafe class AddonMasterBase<T> : IAddonMasterBase where T : unmanaged
{
    protected AddonMasterBase(nint addon) => Addon = (T*)addon;
    protected AddonMasterBase(void* addon) => Addon = (T*)addon;

    /// <summary>User-friendly description, for use in plugin settings, etc.</summary>
    public abstract string AddonDescription { get; }
    public T* Addon { get; }
    public AtkUnitBase* Base => (AtkUnitBase*)Addon;
    public bool IsVisible => Base->IsVisible;
    public bool IsAddonReady => GenericHelpers.IsAddonReady(Base);

    /// <summary>True when this addon currently owns keyboard/controller focus.</summary>
    public bool HasFocus
    {
        get
        {
            var focus = AtkStage.Instance()->GetFocus();
            if (focus == null) return false;
            var list = RaptureAtkUnitManager.Instance()->FocusedUnitsList;
            for (var i = 0; i < list.Count; i++)
            {
                var atk = list.Entries[i].Value;
                if (atk != null && atk->RootNode == GenericHelpers.GetRootNode(focus))
                    return true;
            }
            return false;
        }
    }

    public bool IsAddonInFocusList
    {
        get
        {
            var list = RaptureAtkUnitManager.Instance()->FocusedUnitsList;
            for (var i = 0; i < list.Count; i++)
            {
                var atk = list.Entries[i].Value;
                if (atk != null && atk == Base) return true;
            }
            return false;
        }
    }

    public bool IsAddonOnlyFocusListEntry
        => RaptureAtkUnitManager.Instance()->FocusedUnitsList.Count == 1
        && RaptureAtkUnitManager.Instance()->FocusedUnitsList.Entries[0].Value == Base;

    protected bool ClickButtonIfEnabled(AtkComponentButton* button, bool respectHoldButtons = false)
    {
        if (button != null && button->IsEnabled && button->AtkResNode->IsVisible()
            && (!respectHoldButtons || button->GetComponentType() != ComponentType.HoldButton))
        {
            button->ClickAddonButton(Base);
            return true;
        }
        return false;
    }

    protected bool ClickButtonIfEnabled(AtkComponentRadioButton* button)
    {
        if (button != null && button->IsEnabled && button->AtkResNode->IsVisible())
        {
            button->ClickRadioButton(Base);
            return true;
        }
        return false;
    }

    protected internal bool ClickCheckboxIfEnabled(AtkComponentCheckBox* checkbox)
    {
        if (checkbox != null && checkbox->IsEnabled && checkbox->AtkResNode->IsVisible())
        {
            checkbox->ClickCheckBox(Base);
            checkbox->SetChecked(true);
            return true;
        }
        return false;
    }

    protected AtkEvent CreateAtkEvent(byte flags = 0)
    {
        return new AtkEvent
        {
            Listener = (AtkEventListener*)Base,
            Target = &AtkStage.Instance()->AtkEventTarget,
            State = new() { StateFlags = (AtkEventStateFlags)flags },
        };
    }
}

public abstract unsafe class AddonMasterBase : AddonMasterBase<AtkUnitBase>
{
    protected AddonMasterBase(nint addon) : base(addon) { }
    protected AddonMasterBase(void* addon) : base(addon) { }
}

public unsafe interface IAddonMasterBase
{
    string AddonDescription { get; }
    AtkUnitBase* Base { get; }
    bool HasFocus { get; }
    bool IsAddonInFocusList { get; }
    bool IsAddonOnlyFocusListEntry { get; }
    bool IsAddonReady { get; }
    bool IsVisible { get; }
}
