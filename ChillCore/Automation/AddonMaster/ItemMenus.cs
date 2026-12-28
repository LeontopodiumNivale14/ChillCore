using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Component.GUI;

namespace ChillCore.Automation;

// Ported from ECommons (MIT, NightmareXIV): GatheringMasterpiece, MaterializeDialog, Repair

public partial class AddonMaster
{
    /// <summary>Gathering window for collectables. The normal one is <see cref="Gathering"/></summary>
    public unsafe class GatheringMasterpiece : AddonMasterBase<AddonGatheringMasterpiece>
    {
        public GatheringMasterpiece(nint addon) : base(addon) { }
        public GatheringMasterpiece(void* addon) : base(addon) { }

        public override string AddonDescription { get; } = "Collectables gathering window";

        public string ItemName => GenericHelpers.ReadSeString(&Addon->ItemName->NodeText).GetText();
        public uint ItemID => Base->AtkValues[2].UInt;

        public int CurrentCollectability => Base->AtkValues[13].Int;
        public int MaxCollectability => Base->AtkValues[14].Int;
        public uint MinCollectability => Base->AtkValues[65].UInt;
        public uint MidCollectability => Base->AtkValues[66].UInt;
        public uint HighCollectability => Base->AtkValues[67].UInt;

        public uint CurrentIntegrity => Base->AtkValues[62].UInt;
        public uint TotalIntegrity => Base->AtkValues[63].UInt;
        public uint GatherChance => Base->AtkValues[18].UInt;

        public int ScourPower => Base->AtkValues[48].Int;
        public int BrazenPowerMin => Base->AtkValues[49].Int;
        public int BrazenPowerMax => Base->AtkValues[50].Int;
        public int MeticulousPower => Base->AtkValues[51].Int;

        public AtkComponentCheckBox* ScrutinyCheckBox => Addon->GetComponentNodeById(177)->GetAsAtkComponentCheckBox();
        public AtkComponentCheckBox* CollectorsIntuitionCheckBox => Addon->GetComponentNodeById(178)->GetAsAtkComponentCheckBox();
        public AtkComponentButton* HelpButton => Addon->GetComponentButtonById(182);
        public AtkComponentButton* ReturnButton => Addon->GetComponentButtonById(183);

        public void Help() => ClickButtonIfEnabled(HelpButton);
        public void Return() => ClickButtonIfEnabled(ReturnButton);
    }

    /// <summary>The yes/no for extracting materia</summary>
    public unsafe class MaterializeDialog : AddonMasterBase<AddonMaterializeDialog>
    {
        public MaterializeDialog(nint addon) : base(addon) { }
        public MaterializeDialog(void* addon) : base(addon) { }

        public override string AddonDescription { get; } = "Materia extraction window";

        public void Materialize() => ClickButtonIfEnabled(Addon->YesButton);
        public void No() => ClickButtonIfEnabled(Addon->NoButton);
    }

    public unsafe class Repair : AddonMasterBase<AddonRepair>
    {
        public Repair(nint addon) : base(addon) { }
        public Repair(void* addon) : base(addon) { }

        public override string AddonDescription { get; } = "Repair window";

        public void RepairAll() => ClickButtonIfEnabled(Addon->RepairAllButton);
    }
}
