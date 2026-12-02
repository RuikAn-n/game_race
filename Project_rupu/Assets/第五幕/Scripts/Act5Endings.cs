using System.Collections.Generic;

namespace Rupu.Act5
{
    /// <summary>
    /// 10 结局（策划案 §6.3）。结局页只给标题、短诗、「后来」，不显示编号和条件。
    /// 判定顺序：前几幕决定的结局（退守祠堂 / 城在内应在 / 旗烧了 / 把种子留下来 / 均分）→ 父亲的名字 → 无名者 → 城在谱缺 → 城在谱在 → 惨胜。
    /// 「后来」：每条完成的小人物线加一句（文化细化 §8）；完成 10 个以上小互动再多一句巡游人数。
    /// </summary>
    public static class Act5Endings
    {
        public class Ending
        {
            public string id, title;
            public string[] poem;
        }

        public static readonly Dictionary<string, Ending> All = new Dictionary<string, Ending>
        {
            { "CityAndRoster", new Ending { id = "CityAndRoster", title = "城在，谱在", poem = new[] { "城墙还在，", "谱也合上了，", "名字一个不少地站在纸上。" } } },
            { "Bitter", new Ending { id = "Bitter", title = "惨胜", poem = new[] { "谱修好了，", "街上的人比往年少，", "锣鼓声里空了几个位置。" } } },
            { "NamesLost", new Ending { id = "NamesLost", title = "城在，谱缺", poem = new[] { "补纸补不回烧掉的字，", "缺的那几叶，", "留着，等后人来补。" } } },
            { "Retreat", new Ending { id = "Retreat", title = "退守祠堂", poem = new[] { "城墙没有全守住，", "祠堂守住了，", "谱就在祠堂里。" } } },
            { "InnerRot", new Ending { id = "InnerRot", title = "城在，内应在", poem = new[] { "门守住了，", "开门的人还在街上，", "这一页，谁来写？" } } },
            { "FlagBurned", new Ending { id = "FlagBurned", title = "旗烧了", poem = new[] { "旗烧掉了半面，", "补上的新布颜色不一样，", "它还是升起来了。" } } },
            { "Seed", new Ending { id = "Seed", title = "把种子留下来", poem = new[] { "那年的种子，", "今年长成了供桌上的米，", "饿过的人记得。" } } },
            { "Shared", new Ending { id = "Shared", title = "均分", poem = new[] { "没有人吃饱，", "也没有人独自饿死，", "巡游的队伍里人一样多。" } } },
            { "Father", new Ending { id = "Father", title = "父亲的名字", poem = new[] { "涂掉的名字写回去了，", "注一行：民国三十年，上海运输线，", "他不是逃兵。" } } },
            { "Nameless", new Ending { id = "Nameless", title = "无名者", poem = new[] { "谱上留了一行空位，", "空椅上放了一碗饭，", "没有名字的人，也回来了。" } } },
        };

        public static Ending Decide()
        {
            string a3 = Act5Handoff.act3EndingId;
            string id;
            if (a3 == "Retreat" || a3 == "InnerRot" || a3 == "FlagBurned" || a3 == "Seed" || a3 == "Shared") id = a3;
            else if (Act5State.fatherTruth && Act5State.fatherPhoto && Act5State.namesWritten >= 3 && Act5State.pagesLost <= 2) id = "Father";
            else if (Act5State.Done("B5") && Act5State.Done("G9") && Act5State.Done("G14")) id = "Nameless";
            else if (Act5State.pagesLost >= 4) id = "NamesLost";
            else if (Act5State.roadSacrifice && Act5State.flagFormation && Act5State.dragonLantern && Act5State.SmallDone >= 6) id = "CityAndRoster";
            else id = "Bitter";
            var e = All[id];
            Act5State.endingId = Act5Handoff.endingId = e.id;
            Act5State.endingTitle = Act5Handoff.endingTitle = e.title;
            return e;
        }

        /// <summary>「后来」：小人物回响（文化细化 §8），按完成情况挑句子。</summary>
        public static List<string> Afterwards()
        {
            var L = new List<string>();
            if (Act5State.Done("G1")) L.Add("林阿婆的儿子没有进谱，名签挂在名墙上；她每年中元多摆一只碗。");
            if (Act5State.Done("G2") || Act5State.Done("G6")) L.Add("小满学会了敲鼓。1946 年中元，他走在龙头旁。");
            if (Act5State.Done("G3")) L.Add("祠堂的梁下有一个很小的名字，陈师傅没说是谁。");
            if (Act5State.Done("G4")) L.Add("河灯最多的那一晚，周水第一次笑。");
            if (Act5State.Done("G5")) L.Add("巡游经过盐铺，阿秀往孩子手里塞了一小包盐。");
            if (Act5State.Done("G6")) L.Add("第一声鼓是阿坤敲的，最后一声是小满。");
            if (Act5State.Done("G7")) L.Add("阿良站在队伍最后；有人给他让了一个位置。");
            else L.Add("阿良没有跟上队伍，消失在人群里。");
            if (Act5State.Done("G9")) L.Add("香炉拼回去了，香火接上了。");
            if (Act5State.Done("G13")) L.Add("阿琴举着「寻人」牌，也举着「中元」牌。");
            if (Act5State.SmallDone >= 10) L.Add("那一夜跟着巡游的人，比往年都多。");
            return L;
        }
    }
}
