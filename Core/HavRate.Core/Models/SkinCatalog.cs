using System;
using System.Collections.Generic;
using HavRate.Core.Enums;

namespace HavRate.Core.Models
{
    public sealed class SkinCatalogItem
    {
        public string Name { get; private set; }
        public string Subtitle { get; private set; }
        public string Group { get; private set; }

        public SkinCatalogItem(string name, string subtitle, string group = null)
        {
            Name = name;
            Subtitle = subtitle;
            Group = group;
        }
    }

    public static class SkinCatalog
    {
        public static readonly SkinCatalogItem[] RedSkins = new[]
        {
            new SkinCatalogItem("蚀金玫瑰", "红狼"),
            new SkinCatalogItem("水墨云图", "骇爪"),
            new SkinCatalogItem("维什戴尔", "骇爪 · 明日方舟联动"),
            new SkinCatalogItem("凌霄戍卫", "威龙"),
            new SkinCatalogItem("黑·天际线", "露娜 · 明日方舟联动"),
            new SkinCatalogItem("午夜邮差", "蛊 · 明日方舟联动"),
            new SkinCatalogItem("安魂", "牧羊人"),
            new SkinCatalogItem("狂怒", "乌鲁鲁"),
            new SkinCatalogItem("雷霆之息", "银翼")
        };

        public static readonly SkinCatalogItem[] SpecialGoldSkins = new[]
        {
            new SkinCatalogItem("飞虎", "威龙"),
            new SkinCatalogItem("铁面判官", "威龙"),
            new SkinCatalogItem("蛟龙突击队", "威龙"),
            new SkinCatalogItem("电锯惊魂", "红狼 · 联动"),
            new SkinCatalogItem("送葬人·无题密令", "蜂医 · S5通行证/明日方舟联动")
        };

        public static readonly SkinCatalogItem[] GoldSkins = new[]
        {
            new SkinCatalogItem("壮志凌云", "威龙 · S3通行证"),
            new SkinCatalogItem("街头之王", "牧羊人 · S2通行证"),
            new SkinCatalogItem("守夜人", "无名 · 彩六联动"),
            new SkinCatalogItem("裸蛇", "无名 · 潜龙谍影联动"),
            new SkinCatalogItem("医生", "蜂医 · 彩六联动"),
            new SkinCatalogItem("不破誓约", "深蓝 · S6通行证"),
            new SkinCatalogItem("盾峰", "深蓝 · 彩六联动"),
            new SkinCatalogItem("金牌射手", "露娜 · S7通行证"),
            new SkinCatalogItem("荒原猎手", "乌鲁鲁 · S8通行证"),
            new SkinCatalogItem("未结卷宗", "银翼 · S9通行证"),
            new SkinCatalogItem("西部往事", "疾风 · S10通行证"),
            new SkinCatalogItem("骇客少女", "骇爪 · S11通行证"),
            new SkinCatalogItem("沙漠孤星", "比特 · S12通行证"),
            new SkinCatalogItem("不羁人生", "蛊")
        };

        public static readonly SkinCatalogItem[] KnifeSkins = new[]
        {
            new SkinCatalogItem("赤枭", "S1"),
            new SkinCatalogItem("怜悯", "S2"),
            new SkinCatalogItem("影锋", "S3"),
            new SkinCatalogItem("黑海", "S4"),
            new SkinCatalogItem("北极星", "S5"),
            new SkinCatalogItem("电锯", "S6 · 电锯惊魂联动"),
            new SkinCatalogItem("信条", "S7"),
            new SkinCatalogItem("暗星", "S8"),
            new SkinCatalogItem("坠星者", "S9"),
            new SkinCatalogItem("挽歌", "S10"),
            new SkinCatalogItem("重塑", "S11"),
            new SkinCatalogItem("黑伤", "S12 · 影之刃零联动")
        };

        public static SkinCatalogItem[] GetCatalog(SkinCategory category)
        {
            switch (category)
            {
                case SkinCategory.Red: return RedSkins;
                case SkinCategory.SpecialGold: return SpecialGoldSkins;
                case SkinCategory.Gold: return GoldSkins;
                case SkinCategory.Knife: return KnifeSkins;
                default: return new SkinCatalogItem[0];
            }
        }

        public static List<string> ToggleSelection(
            IList<string> current,
            string skinName,
            IList<SkinCatalogItem> catalog)
        {
            var selected = new HashSet<string>(current, StringComparer.Ordinal);
            if (!selected.Add(skinName))
            {
                selected.Remove(skinName);
            }

            var ordered = new List<string>(selected.Count);
            for (int i = 0; i < catalog.Count; i++)
            {
                string name = catalog[i].Name;
                if (selected.Contains(name))
                {
                    ordered.Add(name);
                }
            }
            return ordered;
        }
    }
}
