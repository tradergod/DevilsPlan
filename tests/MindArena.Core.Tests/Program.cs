using System;
using System.Collections.Generic;
using System.Linq;
using MindArena.Core;
using MindArena.Core.Protocol;
using MindArena.Core.Update;
using MindArena.Core.WallGo2;
using MindArena.Core.EquationTrafficLight;
using MindArena.Core.PointGomoku;
using MindArena.Core.Gradation;
using MindArena.Core.SniperHoldem;

internal static class Program
{
    private static int _passed;
    private static int _failed;

    private static void Assert(bool cond, string msg)
    {
        if (cond) { _passed++; }
        else
        {
            _failed++;
            Console.WriteLine($"  [FAIL] {msg}");
        }
    }

    private static void RunTest(string name, Action body)
    {
        Console.WriteLine($"Running {name}...");
        try { body(); }
        catch (Exception ex)
        {
            _failed++;
            Console.WriteLine($"  [EXCEPTION] {name}: {ex}");
        }
    }

    private static int Main()
    {
        RunTest("1. WallGo2 — Asymmetric Square/Circle Moves, No-Stay, Wall-Break, Territory BFS", TestWallGo2);
        RunTest("2. EquationTrafficLight — Precedence (^ > */ > +-), Free-Grammar Guess, Duplicate Red/Yellow/Green", TestEquationTrafficLight);
        RunTest("3. PointGomoku — Consecutive 3, Tie=NonSelector, Carryover floor(R/2), Exact 5 (Reject 6)", TestPointGomoku);
        RunTest("4. Gradation — Symmetric Shades, Sum<=30 Non-Decreasing, 7-Round Reveal & AI", TestGradation);
        RunTest("5. SniperHoldem — 40-Card No-Flush 7-Hand Eval, FullHouse Triple Sniper, 75-Chip Exit", TestSniperHoldem);
        RunTest("6. NetProtocol — All 5 Games JSON Serialization & State Parsing", TestNetProtocol);
        RunTest("7. UpdateCheckerCore — SemVer Comparison, VersionCode & GitHub Releases JSON Parsing", TestUpdateChecker);

        Console.WriteLine($"\n=== TEST SUMMARY: {_passed} passed, {_failed} failed ===");
        return _failed == 0 ? 0 : 1;
    }

    private static void TestWallGo2()
    {
        // 3-player mode: 2 pieces/player, 1 wall-break each
        var g3 = new WallGo2Engine(3, useDefaultSetup: false);
        g3.SetCustomPieces(new[]
        {
            new WallGoPiece(0, 0, PieceShape.Square, new GridPos(3, 3)),
            new WallGoPiece(1, 0, PieceShape.Circle, new GridPos(0, 0)),
            new WallGoPiece(2, 1, PieceShape.Square, new GridPos(6, 6)),
            new WallGoPiece(3, 1, PieceShape.Circle, new GridPos(6, 0)),
            new WallGoPiece(4, 2, PieceShape.Square, new GridPos(0, 6)),
            new WallGoPiece(5, 2, PieceShape.Circle, new GridPos(1, 5)),
        });

        Assert(g3.WallBreaksRemaining[0] == 1, "3-player mode grants 1 wall-break");
        var sqMoves = g3.GetLegalMoves(0, allowWallBreak: false).Select(m => m.Target).ToHashSet();
        Assert(!sqMoves.Contains(new GridPos(3, 3)), "WallGo2 forbids 0-step stay");
        Assert(sqMoves.Contains(new GridPos(1, 3)) && sqMoves.Contains(new GridPos(3, 5)), "Square moves 1-2 straight");
        Assert(!sqMoves.Contains(new GridPos(2, 4)), "Square CANNOT turn 90 degrees");

        var ciMoves = g3.GetLegalMoves(1, allowWallBreak: false).Select(m => m.Target).ToHashSet();
        Assert(ciMoves.Contains(new GridPos(1, 1)), "Circle moves 1 step + 90-deg turn");
        Assert(!ciMoves.Contains(new GridPos(0, 2)), "Circle CANNOT move 2 steps straight");

        // Wall-break test in 3-player mode
        g3.SetWall(false, 3, 3, true); // Vertical wall between (3,3) and (3,4)
        Assert(!g3.GetLegalMoves(0, allowWallBreak: false).Any(m => m.Target == new GridPos(3, 4)), "Wall blocks Square without wall-break");
        Assert(g3.GetLegalMoves(0, allowWallBreak: true).Any(m => m.Target == new GridPos(3, 4) && m.RequiresWallBreak), "Wall-break enables piercing wall");
        var mvRes = g3.MovePiece(0, 0, new GridPos(3, 4), useWallBreak: true);
        Assert(mvRes.Ok && g3.WallBreaksRemaining[0] == 0 && !g3.HasWallBetween(new GridPos(3, 3), new GridPos(3, 4)), "Wall-break destroys wall and spends charge");
        var wRes = g3.PlaceWall(0, WallSide.Right);
        Assert(wRes.Ok && g3.CurrentPlayer == 1, "Placing wall advances turn to P1");

        // Full 2-player AI vs AI simulation
        var g2 = new WallGo2Engine(2, useDefaultSetup: true);
        Assert(g2.WallBreaksRemaining[0] == 0, "2-player mode has 0 wall-breaks");
        var rng = new SystemRng(42);
        int safety = 0;
        while (g2.Phase != WallGo2Phase.Finished && safety++ < 250)
        {
            var mv = g2.ChooseAIMove(g2.CurrentPlayer, rng);
            Assert(g2.MovePiece(g2.CurrentPlayer, mv.PieceId, mv.Target, mv.UseBreak).Ok, "AI WallGo2 move valid");
            if (g2.Phase == WallGo2Phase.PlaceWall && mv.Wall.HasValue)
                Assert(g2.PlaceWall(g2.CurrentPlayer, mv.Wall.Value).Ok, "AI WallGo2 wall valid");
        }
        Assert(g2.Phase == WallGo2Phase.Finished && g2.WinnerId >= 0, $"2-player WallGo2 finished cleanly in {safety} turns (Winner P{g2.WinnerId})");
    }

    private static void TestEquationTrafficLight()
    {
        Assert(EquationTrafficLightEngine.ValidateSecretEquation("2^5-16=16").Ok, "Valid power equation 2^5-16=16");
        Assert(EquationTrafficLightEngine.ValidateSecretEquation("1+1=2=4/2").Ok, "Valid double-equals equation 1+1=2=4/2");
        Assert(!EquationTrafficLightEngine.ValidateSecretEquation("05+10=15").Ok, "Reject leading zero '05' and wrong length");
        Assert(!EquationTrafficLightEngine.ValidateSecretEquation("005+10=15").Ok, "Reject leading zero multi-digit");
        Assert(!EquationTrafficLightEngine.ValidateSecretEquation("2++3+4=9").Ok, "Reject consecutive operators");
        Assert(!EquationTrafficLightEngine.ValidateSecretEquation("2^5-16=15").Ok, "Reject mathematically false equality");
        Assert(EquationTrafficLightEngine.ValidateGuess("123456789").Ok, "Allow free-grammar scan guess '123456789'");
        Assert(EquationTrafficLightEngine.ValidateGuess("0+-*/=^12").Ok, "Allow consecutive operators in scan guess");

        // Duplicate-count Wordle test: secret = "2^5-16=16" (two '1's, two '6's), guess = "111666=16"
        // Indices: 0:1(Y), 1:1(Y), 2:1(R - only two 1s in secret and index 7 is Green!), wait index 7 is '1' Green!
        // So secret has two '1's: idx 4 and idx 7. Guess has '1' at idx 0,1,2,7 -> idx 7 is Green, leaving 1 remaining '1' -> idx 0 Yellow, idx 1 Red, idx 2 Red!
        var fb = EquationTrafficLightEngine.EvaluateFeedback("2^5-16=16", "111666=16");
        Assert(fb[7] == TrafficLightColor.Green && fb[8] == TrafficLightColor.Green && fb[6] == TrafficLightColor.Green, "Exact greens matched");
        Assert(fb[0] == TrafficLightColor.Yellow && fb[1] == TrafficLightColor.Red && fb[2] == TrafficLightColor.Red, "Exact duplicate-count Yellow/Red handling");

        // Full match test
        var eng = new EquationTrafficLightEngine();
        var rng = new SystemRng(7);
        Assert(eng.SetSecret(0, "2^5-16=16").Ok, "P0 secret set");
        Assert(eng.SetSecret(1, "3^3-12=15").Ok, "P1 secret set");
        Assert(eng.Phase == EquationPhase.Guessing, "Transitions to Guessing");
        Assert(eng.SubmitGuess(0, "123456789", out _).Ok, "P0 turn 1 free-grammar scan");
        Assert(eng.SubmitGuess(1, eng.ChooseAIGuess(1, rng), out _).Ok, "AI turn 1 guess");
        Assert(eng.CurrentTurn == 2, "Advances to turn 2");
        Assert(eng.SubmitGuess(0, "3^3-12=15", out var winRec).Ok && winRec.IsSolved, "P0 solves P1 secret");
        Assert(eng.SubmitGuess(1, "0+-*/=^12", out _).Ok, "P1 fails to solve on same turn");
        Assert(eng.Phase == EquationPhase.Finished && eng.WinnerId == 0, "P0 wins EquationTrafficLight");
    }

    private static void TestPointGomoku()
    {
        var eng = new PointGomokuEngine(firstSelector: 0);
        Assert(!eng.SelectThreePoints(0, new GridPos(7, 7), new GridPos(7, 8), new GridPos(8, 9)).Ok, "Reject bent 3 points");
        Assert(eng.SelectThreePoints(0, new GridPos(7, 6), new GridPos(7, 7), new GridPos(7, 8)).Ok, "Accept consecutive horizontal 3");
        Assert(!eng.SubmitBid(0, 0, 5, 5, out _).Ok, "Reject 0pt bid (min 1pt per spot)");
        Assert(eng.SubmitBid(0, 6, 2, 1, out _).Ok, "P0 bids 6-2-1 (remaining 1 -> carryover 0)");
        Assert(eng.SubmitBid(1, 6, 1, 1, out var res).Ok && res != null, "P1 bids 6-1-1 (remaining 2 -> carryover 1)");

        // Tie on spot 0 (6 vs 6) MUST go to NON-selector (P1)!
        Assert(res.Winners[0] == 1, "Tie goes to NON-selector P1");
        Assert(res.Winners[1] == 0, "Higher bid wins spot 1 (P0)");
        Assert(res.Winners[2] == 1, "Tie on spot 2 (1 vs 1) goes to NON-selector P1");
        Assert(eng.Points[0] == 10, $"P0 carryover floor(1/2)=0 -> 10pt (actual {eng.Points[0]})");
        Assert(eng.Points[1] == 11, $"P1 carryover floor(2/2)=1 -> 11pt (actual {eng.Points[1]})");

        // Exact 5 vs Overline 6 test
        var over = new PointGomokuEngine();
        for (int c = 0; c < 6; c++) over.Board[0, c] = 0;
        Assert(!over.HasExactFiveInARow(0), "6-in-a-row overline does NOT count as win");
        for (int c = 0; c < 5; c++) over.Board[2, c] = 1;
        Assert(over.HasExactFiveInARow(1), "Exact 5-in-a-row counts as win");
    }

    private static void TestGradation()
    {
        Assert(GradationEngine.GetShade(0) == CupShade.Black && GradationEngine.GetShade(6) == CupShade.Black, "Cup 1 & 7 are Black");
        Assert(GradationEngine.GetShade(3) == CupShade.White, "Cup 4 is unique White");
        Assert(!GradationEngine.ValidateSetup(new[] { 0, 1, 5, 4, 6, 7, 7 }).Ok, "Reject non-ascending setup");
        Assert(!GradationEngine.ValidateSetup(new[] { 5, 5, 5, 5, 5, 5, 5 }).Ok, "Reject >2 copies & sum>30");
        Assert(!GradationEngine.ValidateSetup(new[] { 2, 3, 4, 5, 6, 6, 7 }).Ok, "Reject sum 33 > 30");
        Assert(GradationEngine.ValidateSetup(new[] { 0, 1, 5, 5, 6, 6, 7 }).Ok, "Accept valid sum-30 setup");

        var eng = new GradationEngine(firstLeader: 0);
        var rng = new SystemRng(99);
        Assert(eng.SubmitSetup(0, new[] { 0, 1, 5, 5, 6, 6, 7 }).Ok, "P0 setup");
        Assert(eng.SubmitSetup(1, eng.GenerateAISetup(rng)).Ok, "P1 AI setup");

        for (int r = 1; r <= 7; r++)
        {
            int leader = eng.LeaderId;
            int defender = 1 - leader;
            int lCup = eng.ChooseAILeaderCup(leader, rng);
            Assert(eng.LeaderSelectCup(leader, lCup).Ok, $"Round {r} leader picks");
            Assert(eng.GetPendingLeaderShade() == GradationEngine.GetShade(lCup), "Defender sees exact shade");
            int dCup = eng.ChooseAIDefenderCup(defender, rng);
            Assert(eng.DefenderSelectCup(defender, dCup, out var rr).Ok && rr != null, $"Round {r} defender responds");
        }
        Assert(eng.Phase == GradationPhase.Finished, "Gradation completes after 7 rounds");
    }

    private static void TestSniperHoldem()
    {
        // Exact Devil's Plan rule: Full House sniped by TRIPLE rank!
        var fh = SniperHoldemEngine.EvaluateBestFiveOfSix(new[] { 7, 7, 7, 3, 3, 1 });
        Assert(fh.Category == PokerHandCategory.FullHouse && fh.PrimaryRank == 7, "7-7-7-3-3 is '7 Full House'");
        Assert(fh.MatchesSniper(new SniperDeclaration(PokerHandCategory.FullHouse, 7)), "Sniping '7 Full House' hits 7-7-7-3-3");
        Assert(!fh.MatchesSniper(new SniperDeclaration(PokerHandCategory.FullHouse, 3)), "Sniping '3 Full House' misses 7-7-7-3-3");

        // Straight 6-7-8-9-10 -> '10 Straight'
        var st = SniperHoldemEngine.EvaluateBestFiveOfSix(new[] { 6, 7, 8, 9, 10, 2 });
        Assert(st.Category == PokerHandCategory.Straight && st.PrimaryRank == 10, "6-7-8-9-10 is '10 Straight'");

        // Full 5-player AI simulation testing betting, sniper showdown, and 75-chip exit / elimination
        var eng = new SniperHoldemEngine(5, new SystemRng(123));
        int actions = 0;
        while (eng.Phase != SniperHoldemPhase.GameFinished && actions++ < 3000)
        {
            if (eng.Phase == SniperHoldemPhase.ShowdownSummary)
                eng.StartNewHand();
            else
                eng.ExecuteAITurn();
        }
        Assert(eng.HandNumber >= 1 && actions < 3000, $"SniperHoldem simulated cleanly ({eng.HandNumber} hands, phase={eng.Phase})");
    }

    private static void TestNetProtocol()
    {
        string create = NetProtocol.CreateRoom(GameId.WallGo2, "Host");
        Assert(NetProtocol.ReadString(create, "type") == "create_room" && NetProtocol.ReadString(create, "gameId") == "WallGo2", "CreateRoom JSON valid");

        string join = NetProtocol.JoinRoom(" abcd ", "Guest");
        Assert(NetProtocol.ReadString(join, "roomCode") == "ABCD", "JoinRoom trims & uppercases roomCode");

        string wg = NetProtocol.WallGo2Move(2, 3, 4, true);
        Assert(NetProtocol.ReadInt(wg, "pieceId") == 2 && NetProtocol.ReadBool(wg, "useWallBreak"), "WallGo2Move JSON valid");

        string eq = NetProtocol.EquationSetSecret("2^5-16=16");
        Assert(NetProtocol.ReadString(eq, "equation") == "2^5-16=16", "EquationSetSecret JSON valid");

        string pg = NetProtocol.PointGomokuBid(5, 3, 2);
        var bids = NetProtocol.ReadIntArray(pg, "bids");
        Assert(bids.Length == 3 && bids[0] == 5 && bids[1] == 3 && bids[2] == 2, "PointGomokuBid array parsing valid");

        string gr = NetProtocol.GradationSetup(new[] { 0, 1, 5, 5, 6, 6, 7 });
        Assert(NetProtocol.ReadIntArray(gr, "values").Sum() == 30, "GradationSetup array parsing valid");

        string sh = NetProtocol.SniperHoldemSnipe(5, 7);
        Assert(NetProtocol.ReadInt(sh, "category") == 5 && NetProtocol.ReadInt(sh, "primaryRank") == 7, "SniperHoldemSnipe JSON valid");
    }

    private static void TestUpdateChecker()
    {
        Assert(UpdateCheckerCore.IsNewerVersion("0.1.0", "v0.2.0"), "v0.2.0 is newer than 0.1.0");
        Assert(!UpdateCheckerCore.IsNewerVersion("0.2.0", "v0.2.0"), "v0.2.0 is not newer than 0.2.0");
        Assert(!UpdateCheckerCore.IsNewerVersion("0.3.0", "v0.2.9"), "v0.2.9 is not newer than 0.3.0");
        Assert(UpdateCheckerCore.IsNewerVersion("0.2.0", "v0.2.1-beta"), "v0.2.1-beta is newer than 0.2.0");
        Assert(UpdateCheckerCore.ComputeAndroidVersionCode("0.1.0") == 100, "0.1.0 -> versionCode 100");
        Assert(UpdateCheckerCore.ComputeAndroidVersionCode("0.2.0") == 200, "0.2.0 -> versionCode 200");
        Assert(UpdateCheckerCore.ComputeAndroidVersionCode("1.2.3") == 10203, "1.2.3 -> versionCode 10203");

        string sampleGhJson = @"{
          ""tag_name"": ""v0.2.0"",
          ""name"": ""Mind Arena v0.2.0 (Auto-Update)"",
          ""html_url"": ""https://github.com/tradergod/DevilsPlan/releases/tag/v0.2.0"",
          ""body"": ""- Added GitHub Release auto-update\n- Added Android in-app APK installer"",
          ""assets"": [
            {
              ""name"": ""qa_checklist.md"",
              ""size"": 7930,
              ""browser_download_url"": ""https://github.com/tradergod/DevilsPlan/releases/download/v0.2.0/qa_checklist.md""
            },
            {
              ""name"": ""MindArena-v0.2.0.apk"",
              ""size"": 19617028,
              ""browser_download_url"": ""https://github.com/tradergod/DevilsPlan/releases/download/v0.2.0/MindArena-v0.2.0.apk""
            }
          ]
        }";

        var rNew = UpdateCheckerCore.EvaluateGitHubReleaseJson("0.1.0", sampleGhJson);
        Assert(rNew.Success && rNew.UpdateAvailable, "Detects update v0.2.0 from 0.1.0");
        Assert(rNew.LatestRelease.ApkFileName == "MindArena-v0.2.0.apk", "Extracts exact APK filename");
        Assert(rNew.LatestRelease.ApkSizeBytes == 19617028, "Extracts exact APK byte size");
        Assert(rNew.LatestRelease.ApkDownloadUrl.EndsWith("MindArena-v0.2.0.apk"), "Extracts exact APK download URL");

        var rSame = UpdateCheckerCore.EvaluateGitHubReleaseJson("0.2.0", sampleGhJson);
        Assert(rSame.Success && !rSame.UpdateAvailable, "Does not prompt update when already on v0.2.0");
    }
}
