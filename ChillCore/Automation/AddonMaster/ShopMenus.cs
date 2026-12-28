using ChillCore.Services;
using FFXIVClientStructs.FFXIV.Component.GUI;
using Lumina.Excel.Sheets;
using System.Collections.Generic;

namespace ChillCore.Automation;

// Ported from ECommons (MIT, NightmareXIV): Shop, ShopExchangeCurrency, ShopExchangeItemDialog, InclusionShop

public partial class AddonMaster
{
    /// <summary>Your normal gil shop</summary>
    public unsafe class Shop : AddonMasterBase
    {
        public Shop(nint addon) : base(addon) { }
        public Shop(void* addon) : base(addon) { }

        public override string AddonDescription { get; } = "Basic gil shop window";

        public uint NumEntries => Addon->AtkValues[2].UInt;

        public ShopItemInfo[] ShopItems
        {
            get
            {
                var ret = new List<ShopItemInfo>();
                for (var i = 0; i < NumEntries; i++)
                {
                    var itemId = Addon->AtkValues[441 + i].UInt;
                    if (itemId == 0)
                        continue;
                    ret.Add(new(this, i) { ItemId = itemId, CostAmount = Addon->AtkValues[75 + i].UInt });
                }
                return [.. ret];
            }
        }

        public class ShopItemInfo(Shop master, int index)
        {
            public uint ItemId;
            public uint CostAmount;

            public void Select(int amount = 1) => Callback.Fire(master.Base, true, 0, index, amount);
        }
    }

    /// <summary>Shops where you're paying with a currency (cosmocredits, tomestones, etc.)</summary>
    public unsafe class ShopExchangeCurrency : AddonMasterBase
    {
        public ShopExchangeCurrency(nint addon) : base(addon) { }
        public ShopExchangeCurrency(void* addon) : base(addon) { }

        public override string AddonDescription { get; } = "Currency exchange window";

        public uint NumEntries => Addon->AtkValues[4].UInt;
        /// <summary>How much of the currency you have</summary>
        public uint CurrencyAmount => Addon->AtkValues[86].UInt;
        /// <summary>Item id of the currency. The addon only has the icon, so this goes through the whole item sheet to find it. Don't call it every frame</summary>
        public uint CurrencyId
        {
            get
            {
                var iconId = Addon->AtkValues[87].UInt;
                return Svc.Data.GetExcelSheet<Item>().FirstOrDefault(x => x.Icon == iconId).RowId;
            }
        }

        /// <summary>Just the ones that are "currency -> item". If the shop wants other items for it, then that's laid out differently and isn't in here</summary>
        public ShopItemInfo[] BasicShopItems
        {
            get
            {
                var ret = new List<ShopItemInfo>();
                for (var i = 0; i < NumEntries; i++)
                {
                    var itemId = Addon->AtkValues[1066 + i].UInt;
                    if (itemId == 0)
                        continue;
                    ret.Add(new(this)
                    {
                        ItemId = itemId,
                        Index = Addon->AtkValues[1310 + i].UInt,
                        CostAmount = Addon->AtkValues[456 + i].UInt,
                    });
                }
                return [.. ret];
            }
        }

        public class ShopItemInfo(ShopExchangeCurrency master)
        {
            public uint ItemId;
            public uint Index;
            public uint CostAmount;

            public void Select(int amount = 1) => Callback.Fire(master.Base, true, 0, Index, amount);
        }
    }

    /// <summary>The "are you sure" that pops up when you're exchanging for something</summary>
    public unsafe class ShopExchangeItemDialog : AddonMasterBase
    {
        public ShopExchangeItemDialog(nint addon) : base(addon) { }
        public ShopExchangeItemDialog(void* addon) : base(addon) { }

        public override string AddonDescription { get; } = "Item exchange confirmation";

        public AtkComponentButton* ExchangeButton => Addon->GetComponentButtonById(18);
        public AtkComponentButton* CancelButton => Addon->GetComponentButtonById(19);

        public void Exchange() => ClickButtonIfEnabled(ExchangeButton);
        public void Cancel() => ClickButtonIfEnabled(CancelButton);
    }

    /// <summary>Crafter/gatherer scrip shop</summary>
    public unsafe class InclusionShop : AddonMasterBase
    {
        public InclusionShop(nint addon) : base(addon) { }
        public InclusionShop(void* addon) : base(addon) { }

        public override string AddonDescription { get; } = "Crafter/gatherer scrip shop window";

        public uint CurrencyAmount => Addon->AtkValues[297].UInt;
        public uint NumEntries => Addon->AtkValues[298].UInt;

        public ShopItemInfo[] ShopItems
        {
            get
            {
                var ret = new List<ShopItemInfo>();
                for (var i = 0; i < NumEntries; i++)
                {
                    var values = Addon->AtkValues + 300 + i * 18;
                    if (values[0].UInt == 0)
                        continue;
                    ret.Add(new(this, i)
                    {
                        ItemId = values[0].UInt,
                        CurrencyId = values[5].UInt,
                        Cost = values[11].UInt,
                    });
                }
                return [.. ret];
            }
        }

        public class ShopItemInfo(InclusionShop master, int index)
        {
            public uint ItemId;
            public uint CurrencyId;
            public uint Cost;

            public void Select(int amount = 1) => Callback.Fire(master.Base, true, 14, index, amount);
        }
    }
}
