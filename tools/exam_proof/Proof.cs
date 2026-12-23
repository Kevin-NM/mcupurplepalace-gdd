// Proof for level 11, no Unity needed: every question has exactly one answer, a wrong answer never costs more than one lesson, any player gets out, and how long people take.
// dotnet run -c Release --project tools/exam_proof
using System;
using System.Collections.Generic;
using System.Linq;
using MingChuan.Level11_Teaching;

static class Proof
{
    static int fails;
    static void Check(bool ok, string what) { Console.WriteLine((ok ? "pass " : "FAIL ") + what); if (!ok) fails++; }

    /// one question: a single right answer that can be told from what is on show
    static string Fair(ExamRun r)
    {
        var q = r.q; int n = q.step switch { Step.Roll or Step.Eyes => 7, Step.Hall => 4, Step.Profs or Step.Boxes => 3, Step.Stair => ExamRun.MirrorCount, _ => 2 };
        int good = Enumerable.Range(0, n).Count(q.Good); if (good != (q.step == Step.Stair ? ExamRun.Diffs : 1)) return $"{q.step} has {good} answers";
        switch (q.step)
        {
            case Step.Learn: if (q.odd >= 0) return "lesson 1 is odd"; break;
            case Step.Easy: case Step.Plain: case Step.Hard:
                if (q.odd >= 0 && q.odd != ExamRun.Guest && !ExamRun.Ladder(q.step, r.tries[(int)q.step]).Contains(ExamRun.tier[q.odd])) return $"{q.step} asks tier {ExamRun.tier[q.odd]}";
                if (q.odd == ExamRun.Guest && q.step == Step.Easy) return "the guest is early"; if (q.odd == ExamRun.Hot && !r.hasTemp) return "no thermometer"; break;
            case Step.Dark: if (q.odd >= 0 && !ExamRun.darkPool.Contains(q.odd)) return $"{q.odd} cannot be seen by lightning"; break;
            case Step.Hall:
                for (int d = 0; d < 4; d++) { int off = Enumerable.Range(0, 3).Count(f => q.door[d, f] != q.look[f]); if (off != (d == q.right ? 0 : 1)) return $"door {d} is off by {off}"; }
                if (q.wrong.Distinct().Count() != 4) return "two doors with the same mistake"; break;
            case Step.Profs: if (q.faults.Distinct().Count() != 3 || q.faults[q.right] != -1) return "professors"; break;
            case Step.Boxes: if (q.labels.Distinct().Count() != 3 || q.labels[q.right] != ExamRun.TrueLabel) return "boxes"; break;
            case Step.Roll: if (q.tell >= ExamRun.Tells - 1) return "the eyes cannot be seen from the back"; break;
        }
        return null;
    }

    // ---------------------------------------------------------------- how long people take
    /// miss: chance to overlook an oddity of tier 0, 1, 2; pick: chance of a wrong pick where one of several has to be chosen; look: seconds of looking round; think: factor on everything
    sealed record Player(string name, double[] miss, double phantom, double pick, double look, double think, bool reads);
    static (double time, int misses, bool done) Play(int seed, Player p)
    {
        var r = new ExamRun(seed, seed % 3 != 0); var R = new Random(seed * 7 + 1); double t = 3.6; bool Hit(double c) => R.NextDouble() < c; double Vary() => .75 + .5 * R.NextDouble(); const double Speed = 3.1; int guard = 0; var visited = new HashSet<Step>();
        while (r.step != Step.Won && guard++ < 200)
        {
            var s = r.step; var q = r.q; double look = p.look * Vary(); int answer; if (visited.Add(s) && p.reads && s is not (Step.Easy or Step.Plain or Step.Hard)) t += 2.6;
            switch (s)
            {
                case Step.Learn: answer = 0; t += look * 1.3; break;
                case Step.Easy: case Step.Plain: case Step.Dark: case Step.Hard:
                    double m = q.odd < 0 ? p.phantom : p.miss[q.odd == ExamRun.Guest ? 2 - q.guestStage : ExamRun.tier[q.odd]]; bool sees = q.odd >= 0 ? !Hit(m) : Hit(m); answer = sees ? 1 : 0;
                    t += (sees ? look * (.45 + .35 * (q.odd >= 0 ? ExamRun.tier[q.odd] : 1)) : look * 1.25) * (s == Step.Dark ? 1.5 : 1); break;
                case Step.Roll: answer = Hit(p.pick) ? (q.kid + 1 + R.Next(6)) % 7 : q.kid; t += look * .9 + 5 / Speed; break;
                case Step.Hall: answer = Hit(p.pick) ? (q.right + 1 + R.Next(3)) % 4 : q.right; t += 4 * p.think * Vary() + (q.right + 1) * (2.2 * p.think) + (2 + 3.6 * q.right) / Speed; break;
                case Step.Stair:
                    foreach (int d in q.diffs) { t += look * .8 + 1.2; r.Answer(d); if (r.step != Step.Stair) break; }
                    t += 1.6 + Speech(r, s, p); continue;
                case Step.Profs: answer = Hit(p.pick) ? (q.right + 1 + R.Next(2)) % 3 : q.right; t += look * .75 + 3 / Speed; break;
                case Step.Eyes: answer = Hit(p.pick * .5) ? (q.kid + 1 + R.Next(6)) % 7 : q.kid; t += look * .6; break;
                default: answer = Hit(p.pick * .7) ? (q.right + 1 + R.Next(2)) % 3 : q.right; t += look * .5; break;
            }
            if (ExamRun.Exam(s)) t += answer == 0 ? 10.2 / Speed + .5 : 1.4; // down to the lectern, or two steps back to the door
            bool good = r.Answer(answer);
            t += .9; if (!good) t += p.reads ? 4.2 : 2.2; else t += Speech(r, s, p);
        }
        return (t + 15, r.misses, r.step == Step.Won);
    }
    static double Speech(ExamRun r, Step s, Player p) => r.Slip(s) != null ? (p.reads ? 2.8 : .8) : 0;

    static int Main()
    {
        const int N = 40000; string bad = null; int[] odds = new int[5]; var seen = new HashSet<int>(); var pairs = new HashSet<string>(); int worst = 0; bool repeats = false, lost = false, slipTwice = false;
        for (int seed = 0; seed < N && bad == null; seed++)
        {
            var r = new ExamRun(seed, seed % 4 != 0); int odd = 0; var list = new List<int>(); string key = "";
            while (r.step != Step.Won) { bad ??= Fair(r); if (r.q.odd >= 0) { odd++; if (list.Contains(r.q.odd) && r.q.odd != ExamRun.Guest) repeats = true; list.Add(r.q.odd); seen.Add(r.q.odd); } key += r.q.odd + ","; foreach (int a in r.step == Step.Stair ? r.q.diffs.ToArray() : new[] { Enumerable.Range(0, 7).First(r.q.Good) }) r.Answer(a); }
            odds[odd]++; if (seed < 2000) pairs.Add(key); if (r.misses != 0 || !r.stamps.Contains(ExamRun.StampPerfect)) bad ??= "a perfect run is not perfect";
        }
        Check(bad == null, $"{N} perfect runs, every question has exactly one answer{(bad == null ? "" : ": " + bad)}");
        Check(odds[0] + odds[1] + odds[4] == 0, $"two or three odd lessons out of four: {odds[2]} / {odds[3]}"); Check(!repeats, "nothing odd comes twice in a run"); Check(seen.Count == ExamRun.OddCount, $"all {seen.Count} oddities turn up"); Console.WriteLine($"     {pairs.Count} different line-ups in 2000 runs");

        // people who press anything: always out in the end, never thrown back further than one lesson
        int longest = 0, stops = 0; bad = null;
        for (int seed = 0; seed < N; seed++)
        {
            var r = new ExamRun(seed, true); var R = new Random(seed); int n = 0; var slips = new HashSet<string>();
            while (r.step != Step.Won && n < 5000)
            {
                bad ??= Fair(r); var before = r.step; int high = r.furthest; if (R.Next(60) == 0) { r.Again(); if (r.step < ExamRun.BackOf(before)) lost = true; continue; }
                n++; bool good = r.Answer(R.Next(-1, 8)); int drop = (ExamRun.PeriodOf(before) == 0 ? 0 : ExamRun.PeriodOf(before)) - (ExamRun.PeriodOf(r.step) == 0 ? ExamRun.PeriodOf(before) : ExamRun.PeriodOf(r.step)); if (!good) worst = Math.Max(worst, drop); if (r.furthest < high) lost = true;
                if (good && r.step != before) { var s = r.Slip(before); if (s != null && !slips.Add(s)) slipTwice = true; }
            }
            longest = Math.Max(longest, n); if (r.step != Step.Won) stops++; if (slips.Count > ExamRun.SlipCount) slipTwice = true;
        }
        Check(bad == null, "questions stay fair after wrong answers" + (bad == null ? "" : ": " + bad)); Check(stops == 0, $"{N} players pressing at random all get out, longest {longest} answers"); Check(worst <= 1 && !lost, $"a wrong answer costs at most {worst} lesson"); Check(!slipTwice, $"each of the {ExamRun.SlipCount} slips is shown once");
        // a player with one habit: always hand in, always skip
        foreach (int habit in new[] { 0, 1 }) { double sum = 0; for (int seed = 0; seed < 4000; seed++) { var r = new ExamRun(seed, true); int n = 0; while (r.step != Step.Hall && n < 3000) { n++; r.Answer(r.step == Step.Learn ? 0 : habit); } sum += n; } Console.WriteLine($"     always {(habit == 0 ? "hand in" : "skip")}: {sum / 4000:F1} answers for the first three lessons (3 is perfect)"); }

        var people = new[] {
            new Player("熟手", new[] { 0, .02, .06 }, .02, .02, 4.5, .55, false), new Player("一般", new[] { .02, .15, .35 }, .10, .10, 13, 1.15, true), new Player("第一次", new[] { .05, .25, .50 }, .16, .18, 18, 1.4, true), new Player("會漏看的新手", new[] { .12, .42, .70 }, .22, .28, 21, 1.6, true) };
        Console.WriteLine("     玩家　　　　時間中位數　最快一成　最慢一成　重來次數　一次都沒錯");
        foreach (var p in people)
        {
            var runs = Enumerable.Range(0, 20000).Select(s => Play(s, p)).ToList(); var t = runs.Select(x => x.time).OrderBy(x => x).ToList(); string M(double s) => $"{(int)s / 60}:{(int)s % 60:00}";
            Console.WriteLine($"     {p.name,-8}　{M(t[10000])}　{M(t[2000])}　{M(t[18000])}　{runs.Average(x => x.misses):F1}　{runs.Count(x => x.misses == 0) / 200.0:F0}%"); if (runs.Any(x => !x.done)) Check(false, p.name + " never got out");
            if (p.name == "一般") Check(t[10000] is > 210 and < 420, "一般玩家的中位數在 3.5 到 7 分鐘"); if (p.name == "第一次") Check(t[10000] is > 300 and < 420, "第一次玩的中位數在 5 到 7 分鐘"); if (p.name == "會漏看的新手") Check(t[10000] < 480, "新手的中位數不超過 8 分鐘");
        }
        Console.WriteLine(fails == 0 ? "RESULT PASS" : $"RESULT {fails} FAIL"); return fails;
    }
}
