// tests for the seat finding methods of SeatGrid: aisle rule, together, with space, middle score (owner: shankar)
// written before the code for card 511, so they fail first (red) and pass after (green)
using CinemaBooking.DataStructures;

namespace CinemaBooking.Tests;

[TestClass]
public class SeatGridFindTests
{
    // the blocks as one text: A1,A2|A2,A3
    private static string Describe(string[][] blocks)
    {
        string result = "";

        for (int index = 0; index < blocks.Length; index++)
        {
            if (index > 0)
            {
                result += "|";
            }

            result += string.Join(",", blocks[index]);
        }

        return result;
    }

    private static int SeatNumber(string seat_code)
    {
        return int.Parse(seat_code.Substring(1));
    }

    // the three blocks of a 12 seat row, written out so the test does not use the method it checks
    private static bool InOneBlock(int first, int last)
    {
        bool left = first <= 3 && last <= 3;
        bool middle = first >= 4 && first <= 9 && last >= 4 && last <= 9;
        bool right = first >= 10 && last >= 10;
        return left || middle || right;
    }

    private static void BookWholeRow(SeatGrid grid, char row_letter)
    {
        string[] codes = new string[grid.SeatsPerRow];

        for (int index = 0; index < codes.Length; index++)
        {
            codes[index] = row_letter.ToString() + (index + 1);
        }

        Assert.IsTrue(grid.BookSeats(codes));
    }

    // ---- the aisle rule ----

    [TestMethod]
    public void SameAisleBlock_SeatsInOneBlock_IsTrue()
    {
        SeatGrid grid = new SeatGrid(8, 12);

        Assert.IsTrue(grid.SameAisleBlock(1, 3));
        Assert.IsTrue(grid.SameAisleBlock(4, 9));
        Assert.IsTrue(grid.SameAisleBlock(10, 12));
        Assert.IsTrue(grid.SameAisleBlock(5, 5));
    }

    [TestMethod]
    public void SameAisleBlock_AcrossAnAisle_IsFalse()
    {
        SeatGrid grid = new SeatGrid(8, 12);

        Assert.IsFalse(grid.SameAisleBlock(3, 4));
        Assert.IsFalse(grid.SameAisleBlock(4, 3));
        Assert.IsFalse(grid.SameAisleBlock(9, 10));
        Assert.IsFalse(grid.SameAisleBlock(1, 4));
        Assert.IsFalse(grid.SameAisleBlock(3, 10));
        Assert.IsFalse(grid.SameAisleBlock(1, 12));
    }

    // the website draws aisles only when a row has more than 6 seats
    [TestMethod]
    public void SameAisleBlock_RowOfSixOrLess_HasNoAisles()
    {
        SeatGrid grid = new SeatGrid(2, 6);

        Assert.IsTrue(grid.SameAisleBlock(3, 4));
        Assert.IsTrue(grid.SameAisleBlock(1, 6));
    }

    // ---- FindTogether ----

    [TestMethod]
    public void FindTogether_TwoSeats_FindsEveryPairInsideTheBlocks()
    {
        SeatGrid grid = new SeatGrid(8, 12);

        string[][] blocks = grid.FindTogether(2);

        // 2 + 5 + 2 pairs in a row, minus the pairs 3-4 and 9-10 across the aisles
        Assert.AreEqual(72, blocks.Length);
        Assert.AreEqual("A1,A2", string.Join(",", blocks[0]));
        Assert.AreEqual("A2,A3", string.Join(",", blocks[1]));
        Assert.AreEqual("A4,A5", string.Join(",", blocks[2]));
        Assert.AreEqual("A11,A12", string.Join(",", blocks[8]));
        Assert.AreEqual("B1,B2", string.Join(",", blocks[9]));
        Assert.AreEqual("H11,H12", string.Join(",", blocks[71]));
    }

    [TestMethod]
    public void FindTogether_ThreeSeats_FindsEveryTripleInsideTheBlocks()
    {
        SeatGrid grid = new SeatGrid(8, 12);

        string[][] blocks = grid.FindTogether(3);

        Assert.AreEqual(48, blocks.Length);
        Assert.AreEqual("A1,A2,A3", string.Join(",", blocks[0]));
        Assert.AreEqual("A4,A5,A6", string.Join(",", blocks[1]));
        Assert.AreEqual("A10,A11,A12", string.Join(",", blocks[5]));
        Assert.AreEqual("B1,B2,B3", string.Join(",", blocks[6]));
    }

    [TestMethod]
    public void FindTogether_FourSeats_OnlyTheMiddleBlockIsBigEnough()
    {
        SeatGrid grid = new SeatGrid(8, 12);

        string[][] blocks = grid.FindTogether(4);

        Assert.AreEqual(24, blocks.Length);
        Assert.AreEqual("A4,A5,A6,A7", string.Join(",", blocks[0]));
        Assert.AreEqual("A6,A7,A8,A9", string.Join(",", blocks[2]));
        Assert.AreEqual("B4,B5,B6,B7", string.Join(",", blocks[3]));
    }

    [TestMethod]
    public void FindTogether_NeverGivesABlockAcrossAnAisle()
    {
        SeatGrid grid = new SeatGrid(8, 12);

        for (int count = 2; count <= 4; count++)
        {
            string[][] blocks = grid.FindTogether(count);
            Assert.IsGreaterThan(0, blocks.Length, "no blocks for " + count);

            for (int index = 0; index < blocks.Length; index++)
            {
                string[] block = blocks[index];
                int first = SeatNumber(block[0]);
                int last = SeatNumber(block[block.Length - 1]);
                Assert.IsTrue(InOneBlock(first, last), string.Join(",", block));
            }
        }
    }

    [TestMethod]
    public void FindTogether_NeverGivesABlockAcrossRows()
    {
        SeatGrid grid = new SeatGrid(8, 12);

        for (int count = 2; count <= 4; count++)
        {
            string[][] blocks = grid.FindTogether(count);
            Assert.IsGreaterThan(0, blocks.Length, "no blocks for " + count);

            for (int index = 0; index < blocks.Length; index++)
            {
                string[] block = blocks[index];
                Assert.AreEqual(count, block.Length);

                for (int seat = 1; seat < block.Length; seat++)
                {
                    Assert.AreEqual(block[0][0], block[seat][0], string.Join(",", block));
                    Assert.AreEqual(SeatNumber(block[seat - 1]) + 1, SeatNumber(block[seat]), string.Join(",", block));
                }
            }
        }
    }

    // the biggest block is seats 4 to 9, so 7 or more seats can never sit together
    [TestMethod]
    public void FindTogether_MoreSeatsThanTheBiggestBlock_GivesNothing()
    {
        SeatGrid grid = new SeatGrid(8, 12);

        Assert.AreEqual(0, grid.FindTogether(7).Length);
        Assert.AreEqual(0, grid.FindTogether(12).Length);
    }

    [TestMethod]
    public void FindTogether_FullRow_GivesNothing()
    {
        SeatGrid grid = new SeatGrid(1, 12);
        BookWholeRow(grid, 'A');

        Assert.AreEqual(0, grid.FindTogether(2).Length);
        Assert.AreEqual(0, grid.FindTogether(1).Length);
    }

    [TestMethod]
    public void FindTogether_ATakenSeat_SplitsTheBlock()
    {
        SeatGrid grid = new SeatGrid(8, 12);
        Assert.IsTrue(grid.BookSeats(new string[] { "E6" }));

        string[][] blocks = grid.FindTogether(2);
        string text = Describe(blocks);

        // row E loses the pairs 5-6 and 6-7
        Assert.AreEqual(70, blocks.Length);
        Assert.IsTrue(text.Contains("E4,E5"));
        Assert.IsTrue(text.Contains("E7,E8"));
        Assert.IsFalse(text.Contains("E5,E6"));
        Assert.IsFalse(text.Contains("E6,E7"));
    }

    [TestMethod]
    public void FindTogether_BadCount_GivesNothing()
    {
        SeatGrid grid = new SeatGrid(8, 12);

        Assert.AreEqual(0, grid.FindTogether(0).Length);
        Assert.AreEqual(0, grid.FindTogether(-1).Length);
        Assert.AreEqual(0, grid.FindTogether(13).Length);
    }

    [TestMethod]
    public void FindTogether_RowOfSix_HasNoAisleToCross()
    {
        SeatGrid grid = new SeatGrid(2, 6);

        string[][] blocks = grid.FindTogether(4);

        Assert.AreEqual("A1,A2,A3,A4|A2,A3,A4,A5|A3,A4,A5,A6|B1,B2,B3,B4|B2,B3,B4,B5|B3,B4,B5,B6", Describe(blocks));
    }

    // the arm only suggests: finding seats must not book any
    [TestMethod]
    public void FindTogether_DoesNotBookAnything()
    {
        SeatGrid grid = new SeatGrid(8, 12);

        grid.FindTogether(2);
        grid.FindWithSpace(2);

        Assert.AreEqual(0, grid.ListTakenSeats().Length);
    }

    // FindWithSpace

    [TestMethod]
    public void FindWithSpace_TwoSeats_NeedsAFreeSeatOnBothSides()
    {
        SeatGrid grid = new SeatGrid(8, 12);

        string[][] blocks = grid.FindWithSpace(2);

        // in a row: 2-3, 4-5, 5-6, 6-7, 7-8, 8-9 and 10-11 (1-2 and 11-12 have no seat on one side)
        Assert.AreEqual(56, blocks.Length);
        Assert.AreEqual("A2,A3", string.Join(",", blocks[0]));
        Assert.AreEqual("A4,A5", string.Join(",", blocks[1]));
        Assert.AreEqual("A10,A11", string.Join(",", blocks[6]));
        Assert.AreEqual("B2,B3", string.Join(",", blocks[7]));
        Assert.AreEqual("H10,H11", string.Join(",", blocks[55]));
    }

    [TestMethod]
    public void FindWithSpace_ThreeSeats_NeedsAFreeSeatOnBothSides()
    {
        SeatGrid grid = new SeatGrid(8, 12);

        string[][] blocks = grid.FindWithSpace(3);

        Assert.AreEqual(32, blocks.Length);
        Assert.AreEqual("A4,A5,A6", string.Join(",", blocks[0]));
        Assert.AreEqual("A7,A8,A9", string.Join(",", blocks[3]));
        Assert.AreEqual("B4,B5,B6", string.Join(",", blocks[4]));
    }

    [TestMethod]
    public void FindWithSpace_NeverUsesTheEndOfARow()
    {
        SeatGrid grid = new SeatGrid(8, 12);

        for (int count = 1; count <= 4; count++)
        {
            string[][] blocks = grid.FindWithSpace(count);
            Assert.IsGreaterThan(0, blocks.Length, "no blocks for " + count);

            for (int index = 0; index < blocks.Length; index++)
            {
                string[] block = blocks[index];
                Assert.IsGreaterThanOrEqualTo(2, SeatNumber(block[0]), string.Join(",", block));
                Assert.IsLessThanOrEqualTo(11, SeatNumber(block[block.Length - 1]), string.Join(",", block));
            }
        }
    }

    [TestMethod]
    public void FindWithSpace_ATakenNeighbour_TakesTheBlockOut()
    {
        SeatGrid grid = new SeatGrid(1, 12);
        Assert.IsTrue(grid.BookSeats(new string[] { "A3" }));

        string[][] blocks = grid.FindWithSpace(2);

        // 2-3 holds the taken seat, 4-5 has the taken seat A3 beside it, 9-10 crosses an aisle
        Assert.AreEqual("A5,A6|A6,A7|A7,A8|A8,A9|A10,A11", Describe(blocks));
    }

    [TestMethod]
    public void FindWithSpace_SmallRow_HandlesBothEnds()
    {
        SeatGrid grid = new SeatGrid(1, 4);

        Assert.AreEqual("A2,A3", Describe(grid.FindWithSpace(2)));
        Assert.AreEqual(0, grid.FindWithSpace(3).Length);
    }

    [TestMethod]
    public void FindWithSpace_FullRowOrBadCount_GivesNothing()
    {
        SeatGrid grid = new SeatGrid(1, 12);
        BookWholeRow(grid, 'A');

        Assert.AreEqual(0, grid.FindWithSpace(2).Length);
        Assert.AreEqual(0, new SeatGrid(8, 12).FindWithSpace(0).Length);
        Assert.AreEqual(0, new SeatGrid(8, 12).FindWithSpace(-1).Length);
        Assert.AreEqual(0, new SeatGrid(8, 12).FindWithSpace(13).Length);
    }

    // MiddleScore

    [TestMethod]
    public void MiddleScore_E6_IsAboveA1()
    {
        SeatGrid grid = new SeatGrid(8, 12);

        Assert.IsGreaterThan(grid.MiddleScore("A1"), grid.MiddleScore("E6"));
    }

    // rows D and E and seats 6 and 7 are the middle of an 8 by 12 room
    [TestMethod]
    public void MiddleScore_TheFourMiddleSeats_ScoreTheSameAndTheMost()
    {
        SeatGrid grid = new SeatGrid(8, 12);

        Assert.AreEqual(16, grid.MiddleScore("D6"));
        Assert.AreEqual(16, grid.MiddleScore("D7"));
        Assert.AreEqual(16, grid.MiddleScore("E6"));
        Assert.AreEqual(16, grid.MiddleScore("E7"));
    }

    [TestMethod]
    public void MiddleScore_CloserToTheMiddle_ScoresHigher()
    {
        SeatGrid grid = new SeatGrid(8, 12);

        Assert.IsGreaterThan(grid.MiddleScore("E3"), grid.MiddleScore("E5"));
        Assert.IsGreaterThan(grid.MiddleScore("E1"), grid.MiddleScore("E3"));
        Assert.IsGreaterThan(grid.MiddleScore("A6"), grid.MiddleScore("E6"));
        Assert.IsGreaterThan(grid.MiddleScore("B6"), grid.MiddleScore("C6"));
    }

    [TestMethod]
    public void MiddleScore_OppositeCorners_ScoreTheSame()
    {
        SeatGrid grid = new SeatGrid(8, 12);

        Assert.AreEqual(grid.MiddleScore("A1"), grid.MiddleScore("H12"));
        Assert.AreEqual(grid.MiddleScore("A12"), grid.MiddleScore("H1"));
        Assert.AreEqual(grid.MiddleScore("A1"), grid.MiddleScore("A12"));
        Assert.IsGreaterThan(grid.MiddleScore("H12"), grid.MiddleScore("E6"));
    }

    [TestMethod]
    public void MiddleScore_BadCode_IsMinusOne()
    {
        SeatGrid grid = new SeatGrid(8, 12);

        Assert.AreEqual(-1, grid.MiddleScore("Z9"));
        Assert.AreEqual(-1, grid.MiddleScore("A13"));
        Assert.AreEqual(-1, grid.MiddleScore("A0"));
        Assert.AreEqual(-1, grid.MiddleScore(""));
    }

    // a 10-seat row has its second aisle after seat 7 (the website draws it at seats_per_row - 3)
    [TestMethod]
    public void SameAisleBlock_TenSeatRow_SecondAisleIsAfterSeatSeven()
    {
        SeatGrid grid = new SeatGrid(2, 10);

        Assert.IsFalse(grid.SameAisleBlock(7, 8));
        Assert.IsTrue(grid.SameAisleBlock(4, 7));
        Assert.IsTrue(grid.SameAisleBlock(8, 10));
        Assert.IsFalse(grid.SameAisleBlock(3, 4));
    }

    [TestMethod]
    public void FindTogether_TenSeatRow_NeverGivesABlockWithBothSevenAndEight()
    {
        SeatGrid grid = new SeatGrid(2, 10);

        string[][] blocks = grid.FindTogether(2);

        Assert.IsGreaterThan(0, blocks.Length);

        for (int block_index = 0; block_index < blocks.Length; block_index++)
        {
            bool has_seven = false;
            bool has_eight = false;

            for (int seat_index = 0; seat_index < blocks[block_index].Length; seat_index++)
            {
                int seat_number = int.Parse(blocks[block_index][seat_index].Substring(1));

                if (seat_number == 7)
                {
                    has_seven = true;
                }

                if (seat_number == 8)
                {
                    has_eight = true;
                }
            }

            Assert.IsFalse(has_seven && has_eight, "block " + block_index);
        }
    }

    // seats 4 to 7 are the only block of four seats in a 10-seat row
    [TestMethod]
    public void FindTogether_TenSeatRow_FourSeatsFitOnlyInTheMiddleBlock()
    {
        SeatGrid grid = new SeatGrid(1, 10);

        string[][] blocks = grid.FindTogether(4);

        Assert.AreEqual(1, blocks.Length);
        CollectionAssert.AreEqual(new string[] { "A4", "A5", "A6", "A7" }, blocks[0]);
    }
}
