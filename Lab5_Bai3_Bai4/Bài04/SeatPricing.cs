using System.Collections.Generic;
using System.Globalization;

namespace Bai04
{
    public enum SeatTier
    {
        Discount, // Vé vớt: 1/4 giá chuẩn
        Standard, // Vé thường: 1 giá chuẩn
        Vip       // Vé VIP: 2 giá chuẩn
    }

    /// <summary>Sơ đồ ghế (A1-5, B1-5, C1-5) và cách tính giá vé theo Lab 1 - Bài 4.</summary>
    public static class SeatPricing
    {
        public static readonly string[] Rows = { "A", "B", "C" };
        public const int SeatsPerRow = 5;
        public const int SeatsPerRoom = 15;

        private static readonly CultureInfo VietnamCulture = new CultureInfo("vi-VN");

        public static IEnumerable<string> AllSeats()
        {
            foreach (string row in Rows)
            {
                for (int number = 1; number <= SeatsPerRow; number++)
                {
                    yield return row + number;
                }
            }
        }

        public static SeatTier GetTier(string seat)
        {
            switch (seat)
            {
                case "B2":
                case "B3":
                case "B4":
                    return SeatTier.Vip;
                case "A2":
                case "A3":
                case "A4":
                case "C2":
                case "C3":
                case "C4":
                    return SeatTier.Standard;
                default:
                    // A1, A5, C1, C5 (đề không ghi B1, B5 nên xếp vào vé vớt)
                    return SeatTier.Discount;
            }
        }

        public static string GetTierName(string seat)
        {
            switch (GetTier(seat))
            {
                case SeatTier.Vip: return "Vé VIP";
                case SeatTier.Standard: return "Vé thường";
                default: return "Vé vớt";
            }
        }

        public static int GetPrice(string seat, int standardPrice)
        {
            switch (GetTier(seat))
            {
                case SeatTier.Vip: return standardPrice * 2;
                case SeatTier.Standard: return standardPrice;
                default: return standardPrice / 4;
            }
        }

        public static string FormatMoney(int amount)
        {
            return amount.ToString("N0", VietnamCulture) + "đ";
        }
    }
}
