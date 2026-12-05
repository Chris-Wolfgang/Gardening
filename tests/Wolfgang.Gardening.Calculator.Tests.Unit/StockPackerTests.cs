namespace Wolfgang.Gardening.Calculator.Tests.Unit;

public class StockPackerTests
{
    private static readonly LumberKind Wall = new(BoardProfile.TwoBySix, Treatment.PressureTreated);

    private static readonly LumberKind Post = new(BoardProfile.TwoByTwo, Treatment.PressureTreated);



    private static CutPiece Pieces(decimal length, int quantity) => new(Wall, length, quantity, PiecePurpose.LengthWall);



    [Fact]
    public void Pack_when_two_4_ft_pieces_and_8_ft_stock_cuts_one_board_with_no_leftover()
    {
        var eight = new StockOption(Wall, 96m, 10m);

        var result = new StockPacker().Pack([Pieces(48m, 2)], [eight]);

        var board = Assert.Single(result.Boards);
        Assert.Equal(eight, board.Stock);
        Assert.Equal([48m, 48m], board.Cuts);
        Assert.Equal(0m, board.LeftoverInches);
    }



    [Fact]
    public void Pack_when_bed_is_8_by_4_ft_two_courses_buys_six_8_ft_boards()
    {
        var bed = new StackedBoardBed(BoardProfile.TwoBySix, Treatment.PressureTreated, 96m, 48m, 2, cornerPost: null);
        var eight = new StockOption(Wall, 96m, 10m);
        StockOption[] stock = [eight, new StockOption(Wall, 120m, 13m), new StockOption(Wall, 144m, 16m)];

        var result = new StockPacker().Pack(bed.CutList(), stock);

        Assert.Equal([new StockPurchase(eight, 6)], result.Purchases);
        Assert.Equal(60m, result.TotalCost);
    }



    [Fact]
    public void Pack_when_a_longer_board_holds_more_pieces_for_less_picks_the_cheaper_plan()
    {
        var ten = new StockOption(Wall, 120m, 11m);

        var result = new StockPacker().Pack([Pieces(60m, 2)], [new StockOption(Wall, 96m, 10m), ten]);

        Assert.Equal([new StockPurchase(ten, 1)], result.Purchases);
    }



    [Fact]
    public void Pack_when_a_shorter_stock_length_holds_the_cuts_buys_the_shorter_board()
    {
        var four = new StockOption(Wall, 48m, 5m);

        var result = new StockPacker().Pack([Pieces(30m, 1)], [new StockOption(Wall, 96m, 10m), four]);

        Assert.Equal([new StockPurchase(four, 1)], result.Purchases);
        Assert.Equal(18m, result.Boards[0].LeftoverInches);
    }



    [Fact]
    public void Pack_when_two_plans_cost_the_same_picks_the_one_with_fewer_boards()
    {
        var eight = new StockOption(Wall, 96m, 10m);

        var result = new StockPacker().Pack([Pieces(48m, 2)], [new StockOption(Wall, 48m, 5m), eight]);

        Assert.Equal([new StockPurchase(eight, 1)], result.Purchases);
    }



    [Fact]
    public void Pack_when_kerf_leaves_no_room_for_a_second_piece_uses_two_boards()
    {
        var eight = new StockOption(Wall, 96m, 10m);

        var result = new StockPacker(kerfInches: 0.125m).Pack([Pieces(48m, 2)], [eight]);

        Assert.Equal([new StockPurchase(eight, 2)], result.Purchases);
    }



    [Fact]
    public void Pack_when_kerf_is_set_counts_the_cut_that_frees_the_offcut()
    {
        var result = new StockPacker(kerfInches: 0.125m).Pack([Pieces(90m, 1)], [new StockOption(Wall, 96m, 10m)]);

        Assert.Equal(5.875m, Assert.Single(result.Boards).LeftoverInches);
    }



    [Fact]
    public void Pack_when_kerf_is_set_and_pieces_fill_the_board_leaves_nothing()
    {
        var result = new StockPacker(kerfInches: 0.125m).Pack([Pieces(47.9375m, 2)], [new StockOption(Wall, 96m, 10m)]);

        Assert.Equal(0m, Assert.Single(result.Boards).LeftoverInches);
    }



    [Fact]
    public void Pack_when_mixing_stock_lengths_is_cheapest_buys_a_mix()
    {
        // A 12 by 4 ft bed, two courses: four 12 ft walls and four 4 ft ends. Filling only 12 ft boards
        // leaves a 12 ft board cut 4 + 4 + 4 and an 8 ft board cut 4; two 8 ft boards cut 4 + 4 cost less.
        var eight = new StockOption(Wall, 96m, 7.20m);
        var twelve = new StockOption(Wall, 144m, 11.88m);
        StockOption[] stock = [eight, new StockOption(Wall, 120m, 9.45m), twelve, new StockOption(Wall, 192m, 17.28m)];

        var result = new StockPacker().Pack([Pieces(144m, 4), Pieces(48m, 4)], stock);

        Assert.Equal([new StockPurchase(twelve, 4), new StockPurchase(eight, 2)], result.Purchases);
        Assert.Equal(61.92m, result.TotalCost);
        Assert.All(result.Boards, board => Assert.Equal(0m, board.LeftoverInches));
    }



    [Fact]
    public void Pack_when_the_cut_list_is_too_varied_to_search_still_cuts_every_piece()
    {
        // 25 different lengths: 2^25 combinations of pieces left to cut is past MaxSearchSteps.
        var pieces = Enumerable.Range(20, 25).Select(length => Pieces(length, 1)).ToList();
        var eight = new StockOption(Wall, 96m, 10m);

        var result = new StockPacker().Pack(pieces, [eight]);

        Assert.Equal
        (
            pieces.Select(piece => piece.LengthInches).Order(),
            result.Boards.SelectMany(board => board.Cuts).Order()
        );
    }



    [Fact]
    public void Pack_when_there_are_too_many_patterns_to_search_still_cuts_every_piece()
    {
        // 8 lengths, 4 of each: under MaxSearchSteps combinations of pieces, but too many patterns per combination.
        var pieces = Enumerable.Range(10, 8).Select(length => Pieces(length, 4)).ToList();
        var sixteen = new StockOption(Wall, 192m, 20m);

        var result = new StockPacker().Pack(pieces, [sixteen]);

        Assert.Equal(pieces.Sum(piece => piece.Quantity), result.Boards.Sum(board => board.Cuts.Count));
    }



    [Fact]
    public void Pack_when_thousands_of_identical_pieces_cuts_every_piece_without_overflowing_the_stack()
    {
        var eight = new StockOption(Post, 96m, 4m);

        var result = new StockPacker().Pack([new CutPiece(Post, 11m, 8000, PiecePurpose.CornerPost)], [eight]);

        Assert.Equal(8000, result.Boards.Sum(board => board.Cuts.Count));
        Assert.Equal([new StockPurchase(eight, 1000)], result.Purchases);
    }



    [Fact]
    public void Pack_when_thousands_of_pieces_of_two_lengths_finds_the_cheapest_plan()
    {
        var eight = new StockOption(Wall, 96m, 10m);

        var result = new StockPacker().Pack([Pieces(96m, 2000), Pieces(48m, 2000)], [eight]);

        Assert.Equal([new StockPurchase(eight, 3000)], result.Purchases);
    }



    [Fact]
    public void Pack_when_one_size_alone_is_too_big_to_search_fills_boards_in_order()
    {
        // 960 ways to cut 1 in pieces from an 80 ft board, times 2101 piece counts, is past MaxSearchSteps.
        var eighty = new StockOption(Wall, 960m, 50m);

        var result = new StockPacker().Pack([Pieces(1m, 2100)], [eighty]);

        Assert.Equal([new StockPurchase(eighty, 3)], result.Purchases);
        Assert.Equal(2100, result.Boards.Sum(board => board.Cuts.Count));
    }



    [Fact]
    public void Pack_when_one_size_fills_boards_exactly_past_the_search_limit_leaves_no_board_part_used()
    {
        // 2880 one-inch pieces is past MaxSearchSteps, so boards are filled in order; 960 fit an 80 ft board exactly.
        var eighty = new StockOption(Wall, 960m, 50m);

        var result = new StockPacker().Pack([Pieces(1m, 2880)], [eighty]);

        Assert.Equal([new StockPurchase(eighty, 3)], result.Purchases);
        Assert.All(result.Boards, board => Assert.Equal(0m, board.LeftoverInches));
    }



    [Fact]
    public void Pack_when_filling_boards_in_order_puts_shorter_pieces_on_the_offcuts_of_earlier_boards()
    {
        // Past MaxSearchSteps: four 500 in pieces take a board each and leave 460 in on each. The one-inch
        // pieces fill those four offcuts (1840) before the last 160 go on a fifth board.
        var eighty = new StockOption(Wall, 960m, 50m);

        var result = new StockPacker().Pack([Pieces(500m, 4), Pieces(1m, 2000)], [eighty]);

        Assert.Equal([new StockPurchase(eighty, 5)], result.Purchases);
        Assert.Equal(2004, result.Boards.Sum(board => board.Cuts.Count));
    }



    [Fact]
    public void Pack_when_two_patterns_tie_on_cost_and_boards_keeps_the_first_one_found()
    {
        // 6 + 3 and 5 + 4, or 6 + 4 and 5 + 3: both are two boards. The search keeps the first it finds;
        // filling boards in order would give 6 + 4 and 5 + 3.
        var ten = new StockOption(Wall, 10m, 1m);

        var result = new StockPacker().Pack([Pieces(6m, 1), Pieces(5m, 1), Pieces(4m, 1), Pieces(3m, 1)], [ten]);

        IReadOnlyList<decimal>[] expected = [[6m, 3m], [5m, 4m]];
        Assert.Equal
        (
            expected,
            result.Boards.Select(board => board.Cuts)
        );
    }



    [Fact]
    public void Pack_when_the_patterns_are_exactly_the_search_limit_still_searches()
    {
        // 12,499 boards' worth of 10 in pieces plus 6, 5, 4 and 3: 12,500 x 2^4 = 200,000 piece-count
        // combinations, so MaxSearchSteps allows exactly 10 patterns, and there are 10. The search pairs
        // 6 + 3 and 5 + 4; filling boards in order would pair 6 + 4 and 5 + 3.
        var ten = new StockOption(Wall, 10m, 1m);
        CutPiece[] pieces = [Pieces(10m, 12_499), Pieces(6m, 1), Pieces(5m, 1), Pieces(4m, 1), Pieces(3m, 1)];

        var result = new StockPacker().Pack(pieces, [ten]);

        IReadOnlyList<decimal>[] expected = [[6m, 3m], [5m, 4m]];
        Assert.Equal
        (
            expected,
            result.Boards.Skip(12_499).Select(board => board.Cuts)
        );
    }



    [Fact]
    public void Pack_when_the_longest_piece_is_the_stock_length_fills_boards_of_that_length_in_order()
    {
        // Past MaxSearchSteps. Filling 80 ft boards in order puts the one-inch pieces on the offcuts of the
        // 500 in pieces: 6 boards. Searching the sizes in runs keeps them apart: 8 boards.
        var eighty = new StockOption(Wall, 960m, 50m);

        var result = new StockPacker().Pack([Pieces(960m, 1), Pieces(500m, 4), Pieces(1m, 2000)], [eighty]);

        Assert.Equal([new StockPurchase(eighty, 6)], result.Purchases);
    }



    [Fact]
    public void Pack_when_searching_in_runs_beats_filling_boards_in_order_uses_the_runs()
    {
        // Past MaxSearchSteps: 16 pieces that each need a board of their own, then 4, 4, 3, 3, 3, 3.
        // Filling in order cuts 4 + 4, 3 + 3 + 3 and 3: 19 boards. Searching the 4s and 3s as one run
        // cuts 4 + 3 + 3 twice: 18 boards.
        var ten = new StockOption(Wall, 10m, 1m);
        var pieces = Enumerable
            .Range(75, 16)
            .Select(tenths => Pieces(tenths / 10m, 1))
            .Append(Pieces(4m, 2))
            .Append(Pieces(3m, 4))
            .ToList();

        var result = new StockPacker().Pack(pieces, [ten]);

        Assert.Equal([new StockPurchase(ten, 18)], result.Purchases);
    }



    [Fact]
    public void Pack_when_fallback_plans_cost_the_same_picks_the_one_with_fewer_boards()
    {
        // Past MaxSearchSteps: 16 pieces of 33 to 48 in. One 4 ft board each, or two to an 8 ft board,
        // cost the same; the plan with fewer boards wins.
        var four = new StockOption(Wall, 48m, 5m);
        var eight = new StockOption(Wall, 96m, 10m);
        var pieces = Enumerable
            .Range(33, 16)
            .Select(length => Pieces(length, 1))
            .ToList();

        var result = new StockPacker().Pack(pieces, [four, eight]);

        Assert.Equal(8, result.Boards.Count);
        Assert.Equal(80m, result.TotalCost);
    }



    [Fact]
    public void Pack_when_a_run_cannot_be_searched_fills_the_longest_stock()
    {
        // Past MaxSearchSteps. Searching in runs cuts the 700 in piece alone, then fills 80 ft boards with
        // the one-inch pieces: $330. Filling 80 ft boards in order puts 260 one-inch pieces beside the
        // 700 in piece: three 80 ft boards, $300. Filling 40 ft boards with the one-inch pieces would
        // cost $250 but is not a plan the fallback makes.
        var forty = new StockOption(Wall, 480m, 30m);
        var eighty = new StockOption(Wall, 960m, 100m);

        var result = new StockPacker().Pack([Pieces(700m, 1), Pieces(1m, 2100)], [forty, eighty]);

        Assert.Equal([new StockPurchase(eighty, 3)], result.Purchases);
        Assert.Equal(300m, result.TotalCost);
    }



    [Fact]
    public void Pack_when_two_stock_lengths_cost_the_same_buys_the_shorter()
    {
        var four = new StockOption(Wall, 48m, 5m);

        var result = new StockPacker().Pack([Pieces(30m, 1)], [new StockOption(Wall, 96m, 5m), four]);

        Assert.Equal([new StockPurchase(four, 1)], result.Purchases);
        Assert.Equal(18m, Assert.Single(result.Boards).LeftoverInches);
    }



    [Fact]
    public void Pack_when_pieces_are_different_kinds_cuts_each_from_its_own_stock()
    {
        var wallStock = new StockOption(Wall, 96m, 10m);
        var postStock = new StockOption(Post, 96m, 4m);
        CutPiece[] pieces = [Pieces(48m, 2), new CutPiece(Post, 11m, 4, PiecePurpose.CornerPost)];

        var result = new StockPacker().Pack(pieces, [wallStock, postStock]);

        Assert.Equal([new StockPurchase(wallStock, 1), new StockPurchase(postStock, 1)], result.Purchases);
        Assert.Equal(14m, result.Purchases.Sum(purchase => purchase.Cost));
    }



    [Fact]
    public void Pack_when_no_pieces_returns_nothing_to_buy()
    {
        var result = new StockPacker().Pack([Pieces(48m, 0)], [new StockOption(Wall, 96m, 10m)]);

        Assert.Empty(result.Boards);
        Assert.Equal(0m, result.TotalCost);
    }



    [Fact]
    public void Pack_when_no_stock_is_long_enough_throws_InvalidOperationException()
    {
        Assert.Throws<InvalidOperationException>
        (
            () => new StockPacker().Pack([Pieces(100m, 1)], [new StockOption(Wall, 96m, 10m)])
        );
    }



    [Fact]
    public void Pack_when_pieces_is_null_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new StockPacker().Pack(null!, []));
    }



    [Fact]
    public void Pack_when_stock_is_null_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new StockPacker().Pack([], null!));
    }



    [Fact]
    public void Pack_when_a_piece_is_null_throws_ArgumentException()
    {
        var exception = Assert.Throws<ArgumentException>
        (
            () => new StockPacker().Pack([null!], [new StockOption(Wall, 96m, 10m)])
        );

        Assert.Equal("pieces", exception.ParamName);
    }



    [Fact]
    public void Pack_when_a_stock_option_is_null_throws_ArgumentException()
    {
        var exception = Assert.Throws<ArgumentException>
        (
            () => new StockPacker().Pack([Pieces(48m, 1)], [new StockOption(Wall, 96m, 10m), null!])
        );

        Assert.Equal("stock", exception.ParamName);
    }



    [Fact]
    public void Pack_when_a_piece_has_no_kind_throws_ArgumentException()
    {
        var exception = Assert.Throws<ArgumentException>
        (
            () => new StockPacker().Pack([Pieces(48m, 1) with { Kind = null! }], [new StockOption(Wall, 96m, 10m)])
        );

        Assert.Equal("pieces", exception.ParamName);
    }



    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Pack_when_a_piece_length_is_not_positive_throws_ArgumentException(int length)
    {
        var exception = Assert.Throws<ArgumentException>
        (
            () => new StockPacker().Pack([Pieces(length, 2)], [new StockOption(Wall, 96m, 10m)])
        );

        Assert.Equal("pieces", exception.ParamName);
    }



    [Fact]
    public void Pack_when_a_piece_quantity_is_negative_throws_ArgumentException()
    {
        var exception = Assert.Throws<ArgumentException>
        (
            () => new StockPacker().Pack([Pieces(90m, -1)], [new StockOption(Wall, 96m, 10m)])
        );

        Assert.Equal("pieces", exception.ParamName);
    }



    [Fact]
    public void Pack_when_a_piece_quantity_is_zero_cuts_nothing_for_it()
    {
        var result = new StockPacker().Pack([Pieces(90m, 0)], [new StockOption(Wall, 96m, 10m)]);

        Assert.Empty(result.Boards);
    }



    [Fact]
    public void Pack_when_pieces_is_a_lazy_sequence_reads_it_once_and_packs_every_piece()
    {
        var reads = 0;

        IEnumerable<CutPiece> Lazy()
        {
            reads++;
            yield return Pieces(48m, 1);
            yield return Pieces(48m, 1);
        }

        var result = new StockPacker().Pack(Lazy(), [new StockOption(Wall, 96m, 10m)]);

        Assert.Equal(1, reads);
        Assert.Equal([48m, 48m], Assert.Single(result.Boards).Cuts);
    }



    [Fact]
    public void Pack_when_pieces_is_null_names_the_parameter()
    {
        Assert.Equal("pieces", Assert.Throws<ArgumentNullException>(() => new StockPacker().Pack(null!, [])).ParamName);
    }



    [Fact]
    public void Pack_when_stock_is_null_names_the_parameter()
    {
        Assert.Equal("stock", Assert.Throws<ArgumentNullException>(() => new StockPacker().Pack([], null!)).ParamName);
    }



    public static TheoryData<CutPiece?, StockOption?, string> InvalidInputMessages { get; } = new()
    {
        { null, new StockOption(Wall, 96m, 10m), "The cut list contains a null piece." },
        { Pieces(48m, 1) with { Kind = null! }, new StockOption(Wall, 96m, 10m), "A piece in the cut list has no lumber kind." },
        { Pieces(0m, 1), new StockOption(Wall, 96m, 10m), "A LengthWall piece is 0 in long; pieces must be longer than 0 in." },
        { Pieces(48m, -1), new StockOption(Wall, 96m, 10m), "A LengthWall piece has a quantity of -1; the quantity cannot be negative." },
        { Pieces(48m, 1), null, "The stock list contains a null option." },
    };



    [Theory]
    [MemberData(nameof(InvalidInputMessages))]
    public void Pack_when_the_input_is_invalid_says_what_is_wrong(CutPiece? piece, StockOption? option, string expected)
    {
        var exception = Assert.Throws<ArgumentException>(() => new StockPacker().Pack([piece!], [option!]));

        Assert.StartsWith(expected, exception.Message, StringComparison.Ordinal);
    }



    [Fact]
    public void Pack_when_no_stock_is_long_enough_names_the_lumber_and_the_piece()
    {
        var exception = Assert.Throws<InvalidOperationException>
        (
            () => new StockPacker().Pack([Pieces(100m, 1)], [new StockOption(Wall, 96m, 10m)])
        );

        Assert.Equal("No PressureTreated 2x6 stock is long enough for a 100 in piece.", exception.Message);
    }



    [Fact]
    public void Constructor_when_kerf_is_negative_throws_ArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new StockPacker(kerfInches: -0.1m));
    }



    [Fact]
    public void Constructor_when_kerf_is_negative_names_the_parameter_and_says_why()
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => new StockPacker(kerfInches: -0.1m));

        Assert.Equal("kerfInches", exception.ParamName);
        Assert.StartsWith("kerfInches ('-0.1') must be a non-negative value.", exception.Message, StringComparison.Ordinal);
    }



    [Fact]
    public void KerfInches_when_constructed_returns_the_input()
    {
        Assert.Equal(0.125m, new StockPacker(kerfInches: 0.125m).KerfInches);
    }



    [Fact]
    public void PackingResult_when_boards_is_null_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new PackingResult(null!));
    }



    [Fact]
    public void PackingResult_when_boards_is_null_names_the_parameter()
    {
        Assert.Equal("boards", Assert.Throws<ArgumentNullException>(() => new PackingResult(null!)).ParamName);
    }



    [Fact]
    public void StockPurchase_Cost_when_buying_several_boards_is_the_price_times_the_quantity()
    {
        Assert.Equal(30m, new StockPurchase(new StockOption(Wall, 96m, 10m), 3).Cost);
    }



    [Fact]
    public void StockOption_when_kind_is_null_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new StockOption(null!, 96m, 10m));
    }



    [Theory]
    [InlineData(0, 10)]
    [InlineData(96, -1)]
    public void StockOption_when_value_is_out_of_range_throws_ArgumentOutOfRangeException(decimal length, decimal price)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new StockOption(Wall, length, price));
    }
}
