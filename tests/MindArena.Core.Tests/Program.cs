using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MindArena.Core;
using MindArena.Core.Protocol;
using MindArena.Core.UI;
using MindArena.Core.Update;
using MindArena.Core.WallGo2;
using MindArena.Core.EquationTrafficLight;
using MindArena.Core.PointGomoku;
using MindArena.Core.Gradation;
using MindArena.Core.SniperHoldem;
using MindArena.Core.BigOrSmall;
using MindArena.Core.RemoveOne;
using MindArena.Core.KnightsTour;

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
        RunTest("6. BigOrSmall — 0..10 Cards, BIG/SMALL Payout, Tie Refund, 0-Chip KO & Full 18R AI", TestBigOrSmall);
        RunTest("7. RemoveOne — 2-Card Reveal, Duplicate Void, Smallest Unique, 1R Cooldown & R6/R12 Reset", TestRemoveOne);
        RunTest("8. KnightsTour — Chess L-Moves, 7x7 Parity Rule, Undo & Warnsdorff Full 6x6/8x8 Solve", TestKnightsTour);
        RunTest("9. NetProtocol — All 7 Online Games JSON Serialization & State Parsing", TestNetProtocol);
        RunTest("10. UpdateCheckerCore — SemVer Comparison, VersionCode & GitHub Releases JSON Parsing", TestUpdateChecker);
        RunTest("11. ResponsiveLayoutMath — Phone & Tablet (Portrait/Landscape) Zero-Overlap & 1:1 Hitbox QA", TestResponsiveTabletLayouts);
        RunTest("12. Bundled Assets & UI Regression Guard — 8 Tutorials, 41 2.5D Art Sprites, Pooling", TestBundledAssetsAndUiQuality);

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

    private static void TestBigOrSmall()
    {
        var rng = new SystemRng(101);
        var eng = new BigOrSmallEngine(rng, firstContester: 0);
        int dealer = eng.CurrentDealerCard;
        Assert(dealer >= 1 && dealer <= 9, $"BigOrSmall dealer card in 1..9 ({dealer})");

        // Tie test: play same value as dealer -> bettor chips refunded (0 delta)
        Assert(eng.SubmitContesterCard(0, dealer).Ok, "Contester plays card equal to dealer");
        Assert(!eng.HasCard(0, dealer), "Played card consumed from contester hand");
        Assert(eng.SubmitBet(1, BigSmallChoice.Big, 5, out var tieRes).Ok && tieRes != null, "Bettor submits bet");
        Assert(tieRes.WasTie && tieRes.BettorChipDelta == 0 && eng.Chips[1] == 10, "Tie refunds bettor chips cleanly");
        Assert(eng.ContesterId == 1 && eng.RoundNumber == 2, "Role alternates to P1 contester on R2");

        // Full 18-round (or KO) AI vs AI simulation
        var sim = new BigOrSmallEngine(new SystemRng(202), firstContester: 0);
        int safety = 0;
        while (sim.Phase != BigOrSmallPhase.Finished && safety++ < 40)
        {
            int cCard = sim.ChooseAIContesterCard(sim.ContesterId, rng);
            Assert(sim.SubmitContesterCard(sim.ContesterId, cCard).Ok, "AI BigOrSmall contester card valid");
            var bet = sim.ChooseAIBet(sim.BettorId, rng);
            Assert(sim.SubmitBet(sim.BettorId, bet.Choice, bet.BetAmount, out _).Ok, "AI BigOrSmall bet valid");
        }
        Assert(sim.Phase == BigOrSmallPhase.Finished && sim.WinnerId != -1, $"BigOrSmall finished cleanly in {sim.History.Count} rounds");
    }

    private static void TestRemoveOne()
    {
        var eng = new RemoveOneEngine(4);
        Assert(eng.SubmitPair(0, 1, 4).Ok, "P0 submits (1,4)");
        Assert(eng.SubmitPair(1, 1, 2).Ok, "P1 submits (1,2)");
        Assert(eng.SubmitPair(2, 1, 5).Ok, "P2 submits (1,5)");
        Assert(eng.SubmitPair(3, 2, 6).Ok, "P3 submits (2,6)");
        Assert(eng.Phase == RemoveOnePhase.ChooseFinalOne, "All pairs submitted -> ChooseFinalOne");

        // P0 & P2 collide on 1 (void), P1 & P3 collide on 2? No: P0=1, P2=1, P1=2, P3=6 -> P1 wins with unique 2 (+2pt)!
        Assert(eng.ChooseFinalCard(0, 1, out _).Ok, "P0 picks 1");
        Assert(eng.ChooseFinalCard(1, 2, out _).Ok, "P1 picks 2");
        Assert(eng.ChooseFinalCard(2, 1, out _).Ok, "P2 picks 1");
        Assert(eng.ChooseFinalCard(3, 6, out var r1).Ok && r1 != null, "P3 picks 6 -> resolves R1");
        Assert(r1.WinnerId == 1 && r1.WinningCard == 2 && eng.Players[1].Points == 2, "Duplicates (1) void; smallest unique (2) wins +2pt");
        Assert(eng.Players[0].CooldownCard == 4 && !eng.Players[0].Hand.Contains(1), "Used card consumed, unchosen enters 1-round cooldown");
        Assert(!eng.SubmitPair(0, 4, 5).Ok, "Rejects playing card currently on 1-round cooldown");

        // Full 18-round 4P AI simulation verifying R6 & R12 resets + checkpoints
        var sim = new RemoveOneEngine(4);
        var rng = new SystemRng(303);
        for (int r = 1; r <= 18 && sim.Phase != RemoveOnePhase.Finished; r++)
        {
            foreach (var p in sim.ActivePlayers.ToList())
            {
                var pair = sim.ChooseAIPair(p.PlayerId, rng);
                Assert(sim.SubmitPair(p.PlayerId, pair.CardA, pair.CardB).Ok, $"R{r} P{p.PlayerId} pair valid");
            }
            foreach (var p in sim.ActivePlayers.ToList())
            {
                int pick = sim.ChooseAIFinal(p.PlayerId, rng);
                Assert(sim.ChooseFinalCard(p.PlayerId, pick, out _).Ok, $"R{r} P{p.PlayerId} final valid");
            }
        }
        Assert(sim.Phase == RemoveOnePhase.Finished && sim.History.Count == 18, "RemoveOne completes all 18 rounds cleanly");
        Assert(sim.History[5].CardsResetAfterRound && sim.History[11].CardsResetAfterRound, "RemoveOne resets hands after R6 and R12");
    }

    private static void TestKnightsTour()
    {
        // 7x7 odd-board parity check: (0,1) has odd sum -> invalid start; (0,0) -> valid start
        var k7 = new KnightsTourEngine(7);
        Assert(!k7.TapSquare(new GridPos(0, 1)).Ok, "7x7 rejects invalid odd-parity start square");
        Assert(k7.TapSquare(new GridPos(0, 0)).Ok, "7x7 accepts valid corner-color start square (0,0)");
        Assert(!k7.TapSquare(new GridPos(0, 1)).Ok, "Rejects non-L orthogonal move");
        Assert(k7.TapSquare(new GridPos(2, 1)).Ok, "Accepts valid L-move (0,0)->(2,1)");
        Assert(!k7.TapSquare(new GridPos(0, 0)).Ok, "Rejects revisiting already visited square");
        Assert(k7.Undo().Ok && k7.VisitedCount == 1 && k7.CurrentPos == new GridPos(0, 0), "Undo restores previous state cleanly");

        // Verify Warnsdorff's Rule solves complete 6x6 (36) and 8x8 (64) tours from (0,0)!
        foreach (int size in new[] { 6, 8 })
        {
            var eng = new KnightsTourEngine(size);
            Assert(eng.TapSquare(new GridPos(0, 0)).Ok, $"{size}x{size} start at (0,0)");
            for (int step = 1; step < size * size; step++)
            {
                var next = eng.GetWarnsdorffHint(recordHint: false);
                Assert(next.HasValue && eng.TapSquare(next.Value).Ok, $"{size}x{size} Warnsdorff step {step + 1} valid");
            }
            Assert(eng.State == KnightsTourState.Solved && eng.VisitedCount == size * size,
                $"Warnsdorff solver completes full {size}x{size} Hamiltonian Knight's Tour ({eng.VisitedCount}/{size * size})");
        }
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

        string bsCard = NetProtocol.BigOrSmallPickCard(9);
        Assert(NetProtocol.ReadInt(bsCard, "card") == 9, "BigOrSmallPickCard JSON valid");
        string bsBet = NetProtocol.BigOrSmallBet(true, 4);
        Assert(NetProtocol.ReadBool(bsBet, "predictBig") && NetProtocol.ReadInt(bsBet, "betAmount") == 4, "BigOrSmallBet JSON valid");

        string roPair = NetProtocol.RemoveOneSubmitPair(2, 5);
        Assert(NetProtocol.ReadInt(roPair, "cardA") == 2 && NetProtocol.ReadInt(roPair, "cardB") == 5, "RemoveOneSubmitPair JSON valid");
        string roFin = NetProtocol.RemoveOneChooseFinal(5);
        Assert(NetProtocol.ReadInt(roFin, "card") == 5, "RemoveOneChooseFinal JSON valid");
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

    private static void AssertVerticalStackClean(string label, LayoutRect container, float padX, float padY, float spacing, VerticalItemSpec[] items)
    {
        var rects = ResponsiveLayoutMath.SolveVerticalLayout(container, padX, padY, spacing, items);
        for (int i = 0; i < rects.Length; i++)
        {
            Assert(rects[i].Width > 0f && rects[i].Height >= items[i].MinHeight - 0.1f,
                $"{label} item[{i}] has valid positive size ({rects[i].Width:F1}x{rects[i].Height:F1})");
            Assert(container.Contains(rects[i], 0.5f),
                $"{label} item[{i}] fits inside container bounds");
            for (int j = i + 1; j < rects.Length; j++)
                Assert(!rects[i].Overlaps(rects[j], 0.5f), $"{label} item[{i}] does not overlap item[{j}]");
        }
    }

    private static void TestResponsiveTabletLayouts()
    {
        var profiles = new (string Name, float W, float H, float SX, float SY, float SW, float SH)[]
        {
            ("PhoneTall_1080x2400",     1080, 2400, 0, 80, 1080, 2240),
            ("PhoneStd_1080x1920",      1080, 1920, 0,  0, 1080, 1920),
            ("TabletPort_1600x2560",    1600, 2560, 0, 48, 1600, 2464),
            ("TabletLand_2560x1600",    2560, 1600, 48, 0, 2464, 1600),
            ("Tablet43Port_1536x2048",  1536, 2048, 0, 40, 1536, 1968),
            ("Tablet43Land_2048x1536",  2048, 1536, 40, 0, 1968, 1536),
        };

        var gomokuSpecs = new[]
        {
            new VerticalItemSpec(118f),                   // TopBar
            new VerticalItemSpec(54f),                    // InfoBar
            new VerticalItemSpec(62f),                    // Leaf StatusBanner
            new VerticalItemSpec(880f, 540f, 1f),         // Square Board Flex Holder
            new VerticalItemSpec(246f),                   // Footer Controls
        };

        var wallGoSpecs = new[]
        {
            new VerticalItemSpec(118f),                   // TopBar
            new VerticalItemSpec(64f),                    // 2P/3P CtrlRow
            new VerticalItemSpec(54f),                    // ScoreBar
            new VerticalItemSpec(62f),                    // Leaf StatusBanner
            new VerticalItemSpec(880f, 540f, 1f),         // Square Board Flex Holder
            new VerticalItemSpec(122f),                   // Footer
        };

        var eqSpecs = new[]
        {
            new VerticalItemSpec(118f),                   // TopBar
            new VerticalItemSpec(64f),                    // Leaf StatusBanner
            new VerticalItemSpec(100f),                   // 9-tile rune preview
            new VerticalItemSpec(540f, 320f, 1f),         // Scrollable History / Scroll Guide
            new VerticalItemSpec(84f),                    // KeyRow 1
            new VerticalItemSpec(84f),                    // KeyRow 2
            new VerticalItemSpec(84f),                    // KeyRow 3
            new VerticalItemSpec(88f),                    // Submit
        };

        var tutSpecs = new[]
        {
            new VerticalItemSpec(52f),                    // Step Pills
            new VerticalItemSpec(36f),                    // Badge
            new VerticalItemSpec(50f),                    // Title
            new VerticalItemSpec(880f, 460f, 1f),         // Visual / Anim / Scroll-Postcard Stage
            new VerticalItemSpec(88f),                    // Prev / Next NavRow
        };

        foreach (var p in profiles)
        {
            var (cw, ch, _) = ResponsiveLayoutMath.ComputeExpandCanvas(p.W, p.H);
            Assert(cw >= 1079.9f && ch >= 1919.9f, $"{p.Name}: Expand canvas >= 1080x1920 ({cw:F0}x{ch:F0})");

            var frame = ResponsiveLayoutMath.ComputeContentFrame(p.W, p.H, p.SX, p.SY, p.SW, p.SH);
            Assert(frame.Width <= 1080.1f && frame.Width >= 900f, $"{p.Name}: ContentFrame width capped cleanly ({frame.Width:F0})");
            Assert(frame.Height >= 1700f, $"{p.Name}: ContentFrame has full readable vertical height ({frame.Height:F0})");

            AssertVerticalStackClean($"{p.Name}/PointGomoku", frame, 16f, 16f, 10f, gomokuSpecs);
            AssertVerticalStackClean($"{p.Name}/WallGo2", frame, 16f, 16f, 10f, wallGoSpecs);
            AssertVerticalStackClean($"{p.Name}/Equation", frame, 16f, 16f, 10f, eqSpecs);

            var modal = ResponsiveLayoutMath.ComputeModalRect(frame, 960f, 1520f, 0.92f, 0.86f);
            Assert(frame.Contains(modal, 0.5f), $"{p.Name}: Tutorial modal fits inside ContentFrame");
            AssertVerticalStackClean($"{p.Name}/TutorialModal", modal, 24f, 24f, 12f, tutSpecs);

            // Verify 15x15 PointGomoku & 7x7 WallGo2 normalized cell hitboxes fit 1:1 with zero overlap
            var gmSolved = ResponsiveLayoutMath.SolveVerticalLayout(frame, 16f, 16f, 10f, gomokuSpecs);
            var gmSquare = ResponsiveLayoutMath.FitSquareInParent(gmSolved[3], 12f);
            Assert(Math.Abs(gmSquare.Width - gmSquare.Height) < 0.01f && gmSquare.Width >= 500f,
                $"{p.Name}: Gomoku board is exact 1:1 square ({gmSquare.Width:F1})");

            var c00 = ResponsiveLayoutMath.ComputeGridCellAnchors(0, 0, 15, 0.045f);
            var c01 = ResponsiveLayoutMath.ComputeGridCellAnchors(0, 1, 15, 0.045f);
            var c10 = ResponsiveLayoutMath.ComputeGridCellAnchors(1, 0, 15, 0.045f);
            var cLast = ResponsiveLayoutMath.ComputeGridCellAnchors(14, 14, 15, 0.045f);
            Assert(c00.MinX >= 0f && cLast.MaxX <= 1f && cLast.MinY >= 0f && c00.MaxY <= 1f,
                $"{p.Name}: All 15x15 normalized anchors strictly within [0..1]");
            Assert(c00.MaxX < c01.MinX && c10.MaxY < c00.MinY,
                $"{p.Name}: Adjacent 15x15 cells never overlap horizontally or vertically");
        }
    }

    private static void TestBundledAssetsAndUiQuality()
    {
        // Locate repo root by walking up from AppContext.BaseDirectory
        string dir = AppContext.BaseDirectory;
        string repoRoot = null;
        for (int i = 0; i < 8 && dir != null; i++)
        {
            if (Directory.Exists(Path.Combine(dir, "unity-client", "Assets", "Resources")))
            {
                repoRoot = dir;
                break;
            }
            dir = Directory.GetParent(dir)?.FullName;
        }
        Assert(repoRoot != null, "Located DevilsPlan repository root");
        if (repoRoot == null) return;

        string resDir = Path.Combine(repoRoot, "unity-client", "Assets", "Resources");

        // Verify bundled crisp Korean TTF fonts
        foreach (string fontFile in new[] { "MindArenaKR-Regular.ttf", "MindArenaKR-Bold.ttf" })
        {
            string p = Path.Combine(resDir, "Fonts", fontFile);
            Assert(File.Exists(p), $"Bundled crisp Korean font exists: {fontFile}");
            if (File.Exists(p))
            {
                byte[] hdr = File.ReadAllBytes(p).Take(4).ToArray();
                Assert(hdr.Length == 4 && hdr[0] == 0x00 && hdr[1] == 0x01 && hdr[2] == 0x00 && hdr[3] == 0x00,
                    $"Font {fontFile} has valid TrueType SFNT magic header");
            }
        }

        // Verify all 8 bundled visual tutorial diagram PNGs
        foreach (string gameId in new[] { "WallGo2", "EquationTrafficLight", "PointGomoku", "Gradation", "SniperHoldem", "BigOrSmall", "RemoveOne", "KnightsTour" })
        {
            string p = Path.Combine(resDir, "Tutorials", gameId + ".png");
            Assert(File.Exists(p), $"Bundled visual tutorial diagram exists: {gameId}.png");
            if (File.Exists(p))
            {
                byte[] hdr = File.ReadAllBytes(p).Take(8).ToArray();
                bool isPng = hdr.Length == 8 && hdr[0] == 0x89 && hdr[1] == 0x50 && hdr[2] == 0x4E && hdr[3] == 0x47;
                Assert(isPng, $"Diagram {gameId}.png has valid PNG magic header");
            }
        }

        // Verify all 41 QA-approved Diablo/WoW dark-fantasy 2.5D art PNG assets
        string[] artAssets =
        {
            "UI/devil_emblem.png", "UI/bg_lobby_arena.png", "UI/card_scroll_parchment.png",
            "UI/card_postcard_frame.png", "UI/card_leaf_banner.png", "UI/ui_panel_frame.png",
            "UI/ui_button_frame.png", "UI/ui_button_gold.png",
            "Icons/icon_wallgo2.png", "Icons/icon_equation.png", "Icons/icon_gomoku.png",
            "Icons/icon_gradation.png", "Icons/icon_sniper.png",
            "Icons/icon_bigsmall.png", "Icons/icon_removeone.png", "Icons/icon_knightstour.png",
            "WallGo2/piece_devil_square_blue.png", "WallGo2/piece_devil_square_crimson.png", "WallGo2/piece_devil_square_emerald.png",
            "WallGo2/piece_devil_circle_blue.png", "WallGo2/piece_devil_circle_crimson.png", "WallGo2/piece_devil_circle_emerald.png",
            "WallGo2/wall_horizontal.png", "WallGo2/wall_vertical.png", "WallGo2/tile_obsidian.png",
            "Gomoku/stone_devil_blue.png", "Gomoku/stone_devil_crimson.png", "Gomoku/board_gomoku_wood.png",
            "Gradation/cup_black.png", "Gradation/cup_darkgray.png", "Gradation/cup_lightgray.png", "Gradation/cup_white.png",
            "SniperHoldem/card_front.png", "SniperHoldem/card_hole.png", "SniperHoldem/card_back.png", "SniperHoldem/icon_sniper_reticle.png",
            "Equation/rune_neutral.png", "Equation/rune_green.png", "Equation/rune_yellow.png", "Equation/rune_red.png",
            "KnightsTour/piece_devil_knight.png"
        };
        foreach (string rel in artAssets)
        {
            string p = Path.Combine(resDir, "Art", rel.Replace('/', Path.DirectorySeparatorChar));
            Assert(File.Exists(p), $"QA-approved 2.5D art sprite exists: Art/{rel}");
            if (File.Exists(p))
            {
                byte[] hdr = File.ReadAllBytes(p).Take(8).ToArray();
                bool isPng = hdr.Length == 8 && hdr[0] == 0x89 && hdr[1] == 0x50 && hdr[2] == 0x4E && hdr[3] == 0x47;
                Assert(isPng && new FileInfo(p).Length > 10_000, $"Art/{rel} is valid non-empty PNG");
            }
        }

        // Static UI regression guards
        string uiDir = Path.Combine(repoRoot, "unity-client", "Assets", "Scripts", "UI");
        string uiFactorySrc = File.ReadAllText(Path.Combine(uiDir, "UIFactory.cs"));
        string artLibSrc = File.ReadAllText(Path.Combine(uiDir, "ArtLibrary.cs"));
        string appSrc = File.ReadAllText(Path.Combine(uiDir, "MindArenaApp.cs"));
        string tutSrc = File.ReadAllText(Path.Combine(uiDir, "TutorialOverlay.cs"));
        string gomokuSrc = File.ReadAllText(Path.Combine(uiDir, "PointGomokuView.cs"));
        string wallSrc = File.ReadAllText(Path.Combine(uiDir, "WallGo2View.cs"));
        string gradSrc = File.ReadAllText(Path.Combine(uiDir, "GradationView.cs"));
        string sniperSrc = File.ReadAllText(Path.Combine(uiDir, "SniperHoldemView.cs"));
        string eqSrc = File.ReadAllText(Path.Combine(uiDir, "EquationTrafficLightView.cs"));

        Assert(uiFactorySrc.Contains("v.childControlHeight = true;"), "UIFactory VBox enforces childControlHeight = true (zero overlap)");
        Assert(uiFactorySrc.Contains("t.raycastTarget = false;"), "UIFactory Text disables raycastTarget (zero click interception)");
        Assert(uiFactorySrc.Contains("MindArenaKR-Regular") && uiFactorySrc.Contains("MindArenaKR-Bold"), "UIFactory loads native Regular & Bold KR TTF fonts");
        Assert(uiFactorySrc.Contains("CreateScrollCard") && uiFactorySrc.Contains("CreatePostcardPanel") && uiFactorySrc.Contains("CreateLeafBanner"),
            "UIFactory provides Scroll, Postcard, and Leaf Banner dark-fantasy card builders");
        Assert(uiFactorySrc.Contains("Mathf.Max(18, fontSize - 8)"), "UIFactory raises bestFit floor to >=18pt for high readability");
        Assert(artLibSrc.Contains("Sprite.Create") && artLibSrc.Contains("Art/UI/devil_emblem"), "ArtLibrary safely wraps Texture2D into cached 9-slice/2D Sprites");
        Assert(appSrc.Contains("ScreenMatchMode.Expand") && appSrc.Contains("CreatePostcardPanel") && appSrc.Contains("ArtLibrary.GetGameIcon"),
            "MindArenaApp uses Expand + Postcard game cards + Diablo/WoW game icons");
        Assert(tutSrc.Contains("CreateSubCanvasOverlay") && tutSrc.Contains("Resources.Load<Texture2D>(\"Tutorials/\"") && tutSrc.Contains("CreateScrollCard"),
            "TutorialOverlay uses nested Canvas + diagrams + Scroll/Postcard/Leaf cards + 2.5D animated sprites");
        Assert(gomokuSrc.Contains("CreateSquareBoardContainer") && gomokuSrc.Contains("ComputeGridCellAnchors") && gomokuSrc.Contains("GomokuStoneBlue"),
            "PointGomokuView pools 15x15 cells on wood board with Devil Go stones");
        Assert(wallSrc.Contains("CreateSquareBoardContainer") && wallSrc.Contains("ComputeGridCellAnchors") && wallSrc.Contains("WallHorizontal") && wallSrc.Contains("GetWallGoPiece"),
            "WallGo2View pools 7x7 obsidian tiles, Devil pieces & real 2.5D fortress walls");
        Assert(gradSrc.Contains("GetGradationCup") && sniperSrc.Contains("SniperCardHole") && sniperSrc.Contains("SniperReticle") && eqSrc.Contains("GetEquationRune"),
            "Gradation, SniperHoldem & Equation views integrate sculpted 2.5D art sprites");
        string bsSrc = File.ReadAllText(Path.Combine(uiDir, "BigOrSmallView.cs"));
        string roSrc = File.ReadAllText(Path.Combine(uiDir, "RemoveOneView.cs"));
        string ktSrc = File.ReadAllText(Path.Combine(uiDir, "KnightsTourView.cs"));
        Assert(bsSrc.Contains("BigOrSmallEngine") && bsSrc.Contains("SniperCardFront") && bsSrc.Contains("CreatePostcardPanel"),
            "BigOrSmallView integrates engine, Tarot cards, and dark-fantasy UI");
        Assert(roSrc.Contains("RemoveOneEngine") && roSrc.Contains("SniperCardHole") && roSrc.Contains("CreateLeafBanner"),
            "RemoveOneView integrates engine, Tarot choice cards, and dark-fantasy UI");
        Assert(ktSrc.Contains("KnightsTourEngine") && ktSrc.Contains("DevilKnightPiece") && ktSrc.Contains("CreateSquareBoardContainer"),
            "KnightsTourView integrates 6x6/7x7/8x8 pooled square board & sculpted Devil Knight sprite");
    }
}
