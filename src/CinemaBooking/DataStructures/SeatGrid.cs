// the seat grid of one showing: 8 rows x 12 seats, codes A1 to H12 (owner: kushal)
using System;

namespace CinemaBooking.DataStructures
{
    public class SeatGrid
    {
        // true means the seat is taken
        private readonly bool[,] _taken;
        private readonly int _rows;
        private readonly int _seats_per_row;

        // creates a grid where every seat is free
        public SeatGrid(int rows, int seats_per_row)
        {
            _rows = rows;
            _seats_per_row = seats_per_row;
            _taken = new bool[rows, seats_per_row];
        }

        public int Rows
        {
            get { return _rows; }
        }

        public int SeatsPerRow
        {
            get { return _seats_per_row; }
        }

        // turns a code like C5 into row and seat indexes.
        // returns false for a bad format or a seat outside the grid.
        private bool TryGetPosition(string? seat_code, out int row_index, out int seat_index)
        {
            row_index = -1;
            seat_index = -1;

            if (string.IsNullOrEmpty(seat_code) || seat_code.Length < 2)
            {
                return false;
            }

            char row_letter = seat_code[0];

            if (row_letter < 'A' || row_letter > 'Z' || seat_code[1] == '0')
            {
                return false;
            }

            for (int i = 1; i < seat_code.Length; i++)
            {
                if (!char.IsAsciiDigit(seat_code[i]))
                {
                    return false;
                }
            }

            int seat_number;

            if (!int.TryParse(seat_code.Substring(1), out seat_number))
            {
                return false;
            }

            row_index = row_letter - 'A';
            seat_index = seat_number - 1;

            return row_index < _rows && seat_index >= 0 && seat_index < _seats_per_row;
        }

        // true only if the code is valid, inside the grid, and the seat is not taken
        public bool IsSeatFree(string seat_code)
        {
            int row_index;
            int seat_index;

            if (!TryGetPosition(seat_code, out row_index, out seat_index))
            {
                return false;
            }

            return !_taken[row_index, seat_index];
        }

        // books all the seats or none. false if any seat is bad, taken, or listed twice.
        public bool BookSeats(string[] seat_codes)
        {
            if (seat_codes == null || seat_codes.Length == 0)
            {
                return false;
            }

            for (int i = 0; i < seat_codes.Length; i++)
            {
                if (!IsSeatFree(seat_codes[i]))
                {
                    return false;
                }

                for (int j = i + 1; j < seat_codes.Length; j++)
                {
                    if (seat_codes[i] == seat_codes[j])
                    {
                        return false;
                    }
                }
            }

            for (int i = 0; i < seat_codes.Length; i++)
            {
                int row_index;
                int seat_index;
                TryGetPosition(seat_codes[i], out row_index, out seat_index);
                _taken[row_index, seat_index] = true;
            }

            return true;
        }

        // frees all the seats or none. false if any code is bad.
        public bool FreeSeats(string[] seat_codes)
        {
            if (seat_codes == null || seat_codes.Length == 0)
            {
                return false;
            }

            for (int i = 0; i < seat_codes.Length; i++)
            {
                int row_index;
                int seat_index;

                if (!TryGetPosition(seat_codes[i], out row_index, out seat_index))
                {
                    return false;
                }
            }

            for (int i = 0; i < seat_codes.Length; i++)
            {
                int row_index;
                int seat_index;
                TryGetPosition(seat_codes[i], out row_index, out seat_index);
                _taken[row_index, seat_index] = false;
            }

            return true;
        }

        // returns the codes of all taken seats, in order A1, A2, ... H12
        public string[] ListTakenSeats()
        {
            int count = 0;

            for (int r = 0; r < _rows; r++)
            {
                for (int s = 0; s < _seats_per_row; s++)
                {
                    if (_taken[r, s])
                    {
                        count++;
                    }
                }
            }

            string[] result = new string[count];
            int index = 0;

            for (int r = 0; r < _rows; r++)
            {
                for (int s = 0; s < _seats_per_row; s++)
                {
                    if (_taken[r, s])
                    {
                        result[index] = ((char)('A' + r)).ToString() + (s + 1);
                        index++;
                    }
                }
            }

            return result;
        }

        // more than 6 seats in a row means the aisles are drawn, as on the website (card 511)
        private const int MIN_SEATS_FOR_AISLES = 7;
        private const int FIRST_AISLE_AFTER = 3;
        private const int SECOND_AISLE_BEFORE_END = 3;

        // 0 is the left block (seats 1 to 3), 1 the middle, 2 the right block (the last 3 seats, as seats_per_row - 3
        // in seats.js). on a 12-seat row that is seats 1-3, 4-9 and 10-12, on a 10-seat row 1-3, 4-7 and 8-10.
        // a row of 6 seats or less has no aisle, so every seat is in block 0.
        private int AisleBlockOf(int seat_number)
        {
            if (_seats_per_row < MIN_SEATS_FOR_AISLES)
            {
                return 0;
            }

            if (seat_number <= FIRST_AISLE_AFTER)
            {
                return 0;
            }

            if (seat_number <= _seats_per_row - SECOND_AISLE_BEFORE_END)
            {
                return 1;
            }

            return 2;
        }

        // true when no aisle lies between the two seat numbers (1 based).
        // this is the one place for the aisle rule, FindTogether and FindWithSpace both use it.
        public bool SameAisleBlock(int seat_a, int seat_b)
        {
            return AisleBlockOf(seat_a) == AisleBlockOf(seat_b);
        }

        // every block of count free seats side by side in one row, never across an aisle
        public string[][] FindTogether(int count)
        {
            return FindBlocks(count, false);
        }

        // the same blocks, but the seat before and the seat after the block must be free too,
        // so a block at the end of a row is not offered
        public string[][] FindWithSpace(int count)
        {
            return FindBlocks(count, true);
        }

        // goes through the rows from A, and through each row from seat 1, so the order is always the same
        private string[][] FindBlocks(int count, bool need_space)
        {
            if (count < 1 || count > _seats_per_row)
            {
                return new string[0][];
            }

            // a row holds at most one block for every seat, the real ones are copied to a smaller array at the end
            string[][] found = new string[_rows * _seats_per_row][];
            int found_count = 0;

            for (int row = 0; row < _rows; row++)
            {
                for (int first = 0; first + count <= _seats_per_row; first++)
                {
                    if (BlockFits(row, first, count, need_space))
                    {
                        found[found_count] = BuildBlock(row, first, count);
                        found_count++;
                    }
                }
            }

            string[][] result = new string[found_count][];

            for (int index = 0; index < found_count; index++)
            {
                result[index] = found[index];
            }

            return result;
        }

        // first is the 0 based index of the first seat of the block
        private bool BlockFits(int row, int first, int count, bool need_space)
        {
            if (!SameAisleBlock(first + 1, first + count))
            {
                return false;
            }

            for (int index = first; index < first + count; index++)
            {
                if (_taken[row, index])
                {
                    return false;
                }
            }

            if (!need_space)
            {
                return true;
            }

            // the end of a row has no seat on one side
            if (first == 0 || first + count >= _seats_per_row)
            {
                return false;
            }

            return !_taken[row, first - 1] && !_taken[row, first + count];
        }

        private static string[] BuildBlock(int row, int first, int count)
        {
            string[] block = new string[count];

            for (int index = 0; index < count; index++)
            {
                block[index] = ((char)('A' + row)).ToString() + (first + index + 1);
            }

            return block;
        }

        // higher means closer to the middle of the room, -1 for a bad seat code.
        // the distances are doubled, so the middle of an even number of rows or seats is a whole number.
        public int MiddleScore(string seat_code)
        {
            int row_index;
            int seat_index;

            if (!TryGetPosition(seat_code, out row_index, out seat_index))
            {
                return -1;
            }

            int row_distance = Math.Abs(2 * row_index - (_rows - 1));
            int seat_distance = Math.Abs(2 * seat_index - (_seats_per_row - 1));

            return (_rows - 1) + (_seats_per_row - 1) - row_distance - seat_distance;
        }
    }
}