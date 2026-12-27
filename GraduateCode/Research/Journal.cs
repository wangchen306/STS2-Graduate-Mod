namespace Graduate.GraduateCode.Research;

// One entry per independent paper, indexed from 1. A clone never receives a new number.
public enum Stage { Draft, Revision, Published }

public readonly record struct Paper(int Number, int Tier, Stage Stage)
{
    public int Points => 5 - Tier;
}

public sealed class Journal
{
    public const int Threshold = 12;
    private readonly List<Paper> papers = [];
    private readonly int[] counts = new int[5];
    public int Progress { get; private set; }
    public int AtBossEntry { get; private set; }
    public int Published(int tier) => counts[tier];
    public int Score => 4 * counts[1] + 3 * counts[2] + 2 * counts[3] + counts[4];
    public int Total => counts.Sum();
    public int StartingTraining => counts[1];
    public int Gold => 10 * counts[2];
    public int TurnBlock => 4 * counts[3];
    public int VictoryHeal => counts[4];

    public Paper? Find(int number) => number > 0 && number <= papers.Count ? papers[number - 1] : null;

    public List<Paper> AddProgress(int amount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(amount);
        Progress = checked(Progress + amount);
        List<Paper> created = [];
        while (Progress >= Threshold)
        {
            Progress -= Threshold;
            var paper = new Paper(papers.Count + 1, 4, Stage.Draft);
            papers.Add(paper);
            created.Add(paper);
        }
        return created;
    }

    public bool ChangeTier(int number, int tier)
    {
        if (tier is < 1 or > 4 || Find(number) is not { Stage: not Stage.Published } paper ||
            paper.Tier == tier) return false;
        papers[number - 1] = paper with { Tier = tier, Stage = Stage.Draft };
        return true;
    }

    public bool Submit(int number)
    {
        if (Find(number) is not { Stage: Stage.Draft } paper) return false;
        papers[number - 1] = paper with { Stage = Stage.Revision };
        return true;
    }

    public bool Publish(int number)
    {
        if (Find(number) is not { Stage: Stage.Revision } paper) return false;
        papers[number - 1] = paper with { Stage = Stage.Published };
        counts[paper.Tier]++;
        return true;
    }

    public void EnterBoss() => AtBossEntry = Score;

    public void Polish(IEnumerable<int> carried)
    {
        foreach (int number in carried.Distinct())
            if (Find(number) is { Stage: Stage.Draft, Tier: > 1 } paper)
                papers[number - 1] = paper with { Tier = paper.Tier - 1 };
    }

    public string Ending => Score switch
    {
        < 6 => "延期毕业", < 12 => "顺利毕业", < 18 => "优秀毕业生", _ => "直博邀请"
    };

    public string Message => Score switch
    {
        < 6 => "你击败了尖塔中最强大的敌人。手机震了一下。导师发来消息，“你的成果好像还不够毕业要求吧？下学期的组会记得按时参加。”",
        < 12 => "答辩委员会一致同意授予你硕士学位。你走出实验室，卸载了那个陪伴自己三年的远程控制软件。今天的阳光真好。",
        < 18 => "你的照片被挂在学院荣誉墙上。面对前来请教的师弟师妹，你默默地将祖传代码打包，发送给了下一位受害者。",
        _ => "导师满意地翻阅着你的科研成果。“你很有科研天赋，有没有考虑过继续读博？”你注意到，实验室的门不知何时已经关上了。"
    };

    public IEnumerable<string> Titles(IEnumerable<int> pending)
    {
        if (Score >= 6 && Total == counts[4]) yield return "积水成塔";
        if (Score >= 6 && Total == counts[1]) yield return "非一区不投";
        if (counts.Skip(1).All(c => c > 0)) yield return "全面发展";
        if (AtBossEntry < 6 && Score >= 6) yield return "极限毕业";
        if (Total == 0) yield return "零篇一作";
        if (Score < 6 && Score + pending.Distinct().Sum(id =>
                Find(id) is { Stage: not Stage.Published } p ? p.Points : 0) >= 6)
            yield return "在投也是投";
        if (Score >= 24) yield return "科研圣体";
    }

    // Compact, versioned save. In A..L each group of four encodes Q1..Q4 for one stage.
    public string Save() => $"1/{Progress}/{AtBossEntry}/" +
        new string(papers.Select(p => (char)('A' + 4 * (int)p.Stage + p.Tier - 1)).ToArray());

    public static Journal Load(string? save)
    {
        var result = new Journal();
        if (string.IsNullOrEmpty(save)) return result;
        var parts = save.Split('/');
        if (parts.Length != 4 || parts[0] != "1" ||
            !int.TryParse(parts[1], out int progress) || progress is < 0 or >= Threshold ||
            !int.TryParse(parts[2], out int boss) || boss < 0 ||
            parts[3].Any(c => c is < 'A' or > 'L'))
            throw new InvalidDataException("Invalid Graduate journal");
        result.Progress = progress;
        result.AtBossEntry = boss;
        foreach (char c in parts[3])
        {
            int index = c - 'A';
            var paper = new Paper(result.papers.Count + 1, 1 + index % 4, (Stage)(index / 4));
            result.papers.Add(paper);
            if (paper.Stage == Stage.Published) result.counts[paper.Tier]++;
        }
        return result;
    }
}
