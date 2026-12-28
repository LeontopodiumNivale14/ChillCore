using Dalamud.Memory;
using FFXIVClientStructs.FFXIV.Component.GUI;
using System.Collections.Generic;

namespace ChillCore.Automation;

// Ported from ECommons (MIT, NightmareXIV): WKSHud, WKSMission, WKSMissionInfomation, WKSRecipeNotebook, WKSLottery
// Everything for Cosmic Exploration. The game calls it "WKS", so that's why all of the names are like that

public partial class AddonMaster
{
    /// <summary>The main cosmic hud, always there while you're in the area</summary>
    public unsafe class WKSHud : AddonMasterBase
    {
        public WKSHud(nint addon) : base(addon) { }
        public WKSHud(void* addon) : base(addon) { }

        public override string AddonDescription { get; } = "Cosmic Exploration main hud";

        public AtkComponentButton* StellerMissionsButton => Addon->GetComponentButtonById(7);
        public AtkComponentButton* MechOpsButton => Addon->GetComponentButtonById(8);
        public AtkComponentButton* StellerSuccessButton => Addon->GetComponentButtonById(9);
        public AtkComponentButton* InfrastructorIndexButton => Addon->GetComponentButtonById(10);
        public AtkComponentButton* CosmicResearchButton => Addon->GetComponentButtonById(11);
        public AtkComponentButton* CosmicClassTrackerButton => Addon->GetComponentButtonById(12);

        public int CosmoCredit => Addon->AtkValues[2].Int;
        public int LunarCredit => Addon->AtkValues[6].Int;

        public void Mission() => ClickButtonIfEnabled(StellerMissionsButton);
        public void Mech() => ClickButtonIfEnabled(MechOpsButton);
        public void Steller() => ClickButtonIfEnabled(StellerSuccessButton);
        public void Infrastructor() => ClickButtonIfEnabled(InfrastructorIndexButton);
        public void Research() => ClickButtonIfEnabled(CosmicResearchButton);
        public void ClassTracker() => ClickButtonIfEnabled(CosmicClassTrackerButton);
    }

    /// <summary>List of all the missions you can pick up/have done</summary>
    public unsafe class WKSMission : AddonMasterBase
    {
        public WKSMission(nint addon) : base(addon) { }
        public WKSMission(void* addon) : base(addon) { }

        public override string AddonDescription { get; } = "Cosmic Exploration mission list";

        public AtkComponentButton* HelpButton => Addon->GetComponentButtonById(11);
        public AtkComponentButton* MissionLogButton => Addon->GetComponentButtonById(12);
        public AtkComponentButton* MissionSelectionButton => Addon->GetComponentButtonById(13);
        public AtkComponentButton* BasicMissionsButton => Addon->GetComponentButtonById(17);
        public AtkComponentButton* ProvisionalMissionsButton => Addon->GetComponentButtonById(18);
        public AtkComponentButton* CriticalMissionsButton => Addon->GetComponentButtonById(19);

        /// <summary>How many rows are being shown. This counts the headers between them too [A, B, C, D]</summary>
        public uint NumEntries => Addon->AtkValues[33].UInt;
        public uint CurrentTab => Addon->AtkValues[27].UInt;
        public uint NumClasses => Addon->AtkValues[1].UInt;

        public uint SelectedMissionId => Addon->AtkValues[1063].UInt;
        public string SelectedMissionName => ReadString(Addon->AtkValues[1064]) ?? "n/a";

        public StellarMissions[] StellerMissions
        {
            get
            {
                var ret = new List<StellarMissions>();
                for (var i = 0; i < NumEntries; i++)
                {
                    var missionId = Addon->AtkValues[36 + i * 6].UInt;
                    if (missionId == 0) // just a header
                        continue;

                    if (ReadString(Addon->AtkValues[802 + i * 2]) is not { } name)
                        break;

                    ret.Add(new(this, i) { Name = name, MissionId = missionId });
                }
                return [.. ret];
            }
        }

        public ClassDropdown[] SelectClass
        {
            get
            {
                var ret = new ClassDropdown[NumClasses];
                for (var i = 0; i < ret.Length; i++)
                    ret[i] = new(this, Addon->AtkValues[13 + i].Int);
                return ret;
            }
        }

        public class StellarMissions(WKSMission master, int index)
        {
            public string Name { get; set; } = string.Empty;
            public uint MissionId;

            public void Select() => Callback.Fire(master.Base, true, 12, (int)MissionId, index);
            public void Initiate() => Callback.Fire(master.Base, true, 13, (int)MissionId, index);
        }

        public class ClassDropdown(WKSMission master, int index)
        {
            public void Select() => Callback.Fire(master.Base, true, 11, index);
        }

        public void Help() => ClickButtonIfEnabled(HelpButton);
        public void MissionSelection() => ClickButtonIfEnabled(MissionSelectionButton);
        public void MissionLog() => ClickButtonIfEnabled(MissionLogButton);
        public void BasicMissions() => ClickButtonIfEnabled(BasicMissionsButton);
        public void ProvisionalMissions() => ClickButtonIfEnabled(ProvisionalMissionsButton);
        public void CriticalMissions() => ClickButtonIfEnabled(CriticalMissionsButton);
    }

    /// <summary>The mission you're currently on (and yes, the game really does spell it "Infomation")</summary>
    public unsafe class WKSMissionInfomation : AddonMasterBase
    {
        public WKSMissionInfomation(nint addon) : base(addon) { }
        public WKSMissionInfomation(void* addon) : base(addon) { }

        public override string AddonDescription { get; } = "Cosmic Exploration mission information";

        public string? Name => ReadString(Addon->AtkValues[0]);

        // All of these are null if the score isn't being shown
        public uint? CurrentScore => ReadScore(2);
        public uint? SilverScore => ReadScore(3);
        public uint? GoldScore => ReadScore(4);
        /// <summary>This one shows up as "current/max", so you're only getting the current part</summary>
        public uint? CriticalScore => ReadScore(5);

        public AtkComponentButton* CosmoPouchButton => Addon->GetComponentButtonById(34);
        public AtkComponentButton* CosmoCraftingLogButton => Addon->GetComponentButtonById(35);
        public AtkComponentButton* StellerReductionButton => Addon->GetComponentButtonById(36);
        public AtkComponentButton* ReportResultsButton => Addon->GetComponentButtonById(37);
        public AtkComponentButton* AbandonMissionButton => Addon->GetComponentButtonById(38);

        public void CosmoPouch() => ClickButtonIfEnabled(CosmoPouchButton);
        public void CosmoCraftingLog() => ClickButtonIfEnabled(CosmoCraftingLogButton);
        public void StellerReduction() => ClickButtonIfEnabled(StellerReductionButton);
        public void Report() => ClickButtonIfEnabled(ReportResultsButton);
        public void Abandon() => ClickButtonIfEnabled(AbandonMissionButton);

        // Only keeping the digits, since what goes between the thousands is different for every language
        private uint? ReadScore(int index)
        {
            if (Addon->AtkValuesCount <= index || ReadString(Addon->AtkValues[index]) is not { } text)
                return null;
            var digits = string.Concat(text.Split('/')[0].Where(char.IsAsciiDigit));
            return uint.TryParse(digits, out var score) ? score : null;
        }
    }

    /// <summary>Crafting log for whichever mission you're on</summary>
    public unsafe class WKSRecipeNotebook : AddonMasterBase
    {
        public WKSRecipeNotebook(nint addon) : base(addon) { }
        public WKSRecipeNotebook(void* addon) : base(addon) { }

        public override string AddonDescription { get; } = "Cosmic Exploration crafting log";

        public AtkComponentButton* NQItemsButton => Addon->GetComponentButtonById(39);
        public AtkComponentButton* HQItemsButton => Addon->GetComponentButtonById(40);
        public AtkComponentButton* SynthesizeButton => Addon->GetComponentButtonById(50);

        public string SelectedCraftingItem => ReadString(Addon->AtkValues[46]) ?? string.Empty;

        public CraftItems[] CraftingItems
        {
            get
            {
                var ret = new List<CraftItems>();
                for (var i = 0; i < 5; i++)
                {
                    if (ReadString(Addon->AtkValues[35 + i * 2]) is not { } name)
                        break;
                    ret.Add(new(this, i) { Name = name });
                }
                return [.. ret];
            }
        }

        public class CraftItems(WKSRecipeNotebook master, int index)
        {
            public string Name { get; set; } = string.Empty;

            public void Select() => Callback.Fire(master.Base, true, 0, index);
        }

        public void NQItemInput() => ClickButtonIfEnabled(NQItemsButton);
        public void HQItemInput() => ClickButtonIfEnabled(HQItemsButton);
        public void Synthesize() => ClickButtonIfEnabled(SynthesizeButton);
    }

    /// <summary>The gamba wheel</summary>
    public unsafe class WKSLottery : AddonMasterBase
    {
        public WKSLottery(nint addon) : base(addon) { }
        public WKSLottery(void* addon) : base(addon) { }

        public override string AddonDescription { get; } = "Cosmic Exploration lottery wheel";

        public AtkComponentButton* WheelLeftButton => Addon->GetComponentButtonById(29);
        public AtkComponentButton* WheelRightButton => Addon->GetComponentButtonById(39);
        public AtkComponentButton* SpinWheelButton => Addon->GetComponentButtonById(64);

        public WheelItems[] LeftWheelItems => GetWheelItems(89);
        public WheelItems[] RightWheelItems => GetWheelItems(138);

        private WheelItems[] GetWheelItems(int start)
        {
            var ret = new List<WheelItems>();
            for (var i = 0; i < 7; i++)
            {
                var values = Addon->AtkValues + start + i * 7;
                if (values[0].UInt == 0)
                    continue;

                ret.Add(new()
                {
                    itemId = values[0].UInt,
                    itemName = ReadString(values[2]) ?? string.Empty,
                    itemAmount = values[3].UInt,
                });
            }
            return [.. ret];
        }

        public class WheelItems
        {
            public uint itemId;
            public required string itemName;
            public uint itemAmount;
        }

        // There's no SelectWheelRight, because ECommons never figured out the callback for it
        public void SelectWheelLeft()
        {
            Callback.Fire(Base, true, 0, 0);
            Callback.Fire(Base, true, 1, 0);
        }

        /// <summary>Spins it</summary>
        public void ConfirmButton() => ClickButtonIfEnabled(SpinWheelButton);
    }

    /// <summary>Null if the value isn't a string</summary>
    private static unsafe string? ReadString(AtkValue value)
        => value.Type.EqualsAny(AtkValueType.String, AtkValueType.ManagedString, AtkValueType.ConstString)
            ? MemoryHelper.ReadSeStringNullTerminated((nint)value.String.Value).GetText()
            : null;
}
