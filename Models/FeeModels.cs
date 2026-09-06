namespace SchoolManagement.Models;

public class AcademicSessionSetting
{
    public int StartMonth { get; set; } = 1; // 1 = January, 4 = April
    public int EndMonth { get; set; } = 12; // 12 = December, 3 = March
    public int Year { get; set; } = 2026;

    public string StartMonthName => new DateTime(Year, StartMonth, 1).ToString("MMMM");
    public string EndMonthName => new DateTime(Year, EndMonth, 1).ToString("MMMM");
    public string DisplayName => $"{StartMonthName} - {EndMonthName} ({Year})";

    public List<SessionMonthInfo> GetSessionMonths()
    {
        var months = new List<SessionMonthInfo>();
        int currentMonth = StartMonth;
        int currentYear = Year;
        int index = 1;

        while (true)
        {
            var date = new DateTime(currentYear, currentMonth, 1);
            months.Add(new SessionMonthInfo
            {
                Index = index++,
                MonthNumber = currentMonth,
                Year = currentYear,
                MonthName = date.ToString("MMMM"),
                FirstDayOfMonth = date
            });

            if (currentMonth == EndMonth) break;

            currentMonth++;
            if (currentMonth > 12)
            {
                currentMonth = 1;
                currentYear++;
            }

            if (months.Count >= 12) break; // Safety limit
        }

        return months;
    }
}

public class SessionMonthInfo
{
    public int Index { get; set; }
    public int MonthNumber { get; set; }
    public int Year { get; set; }
    public string MonthName { get; set; } = "";
    public DateTime FirstDayOfMonth { get; set; }
}

public class ClassFeeSetting
{
    public int Id { get; set; }
    public string ClassName { get; set; } = "";
    public decimal TuitionFee { get; set; }
    public decimal BusFee { get; set; }
    public decimal BoardingFee { get; set; }
    public decimal OtherFee { get; set; }
    public decimal TotalMonthlyDefault => TuitionFee + BusFee + BoardingFee + OtherFee;
}

public class MonthlyFeeBreakdownItem
{
    public int MonthIndex { get; set; }
    public int MonthNumber { get; set; }
    public int Year { get; set; }
    public string MonthName { get; set; } = "";
    public DateTime FeeMonth { get; set; }
    public decimal TuitionFee { get; set; }
    public decimal BusFee { get; set; }
    public decimal BoardingFee { get; set; }
    public decimal OtherFee { get; set; }
    public decimal TotalFee => TuitionFee + BusFee + BoardingFee + OtherFee;
    public decimal PaidAmount { get; set; }
    public decimal DueAmount => Math.Max(0, TotalFee - PaidAmount);
    public string Status { get; set; } = "Due"; // Paid, Due, Partially Paid
    public DateTime? PaymentDate { get; set; }
    public string? ReceiptNumber { get; set; }
    public int? StudentFeeId { get; set; }
}

public class StudentFeeScheduleSummary
{
    public int StudentId { get; set; }
    public string AdmissionNumber { get; set; } = "";
    public string FullName { get; set; } = "";
    public string ClassName { get; set; } = "";
    public bool UsesBus { get; set; }
    public decimal BusFee { get; set; }
    public bool UsesBoarding { get; set; }
    public decimal BoardingFee { get; set; }
    public AcademicSessionSetting AcademicSession { get; set; } = new();
    public List<MonthlyFeeBreakdownItem> MonthlyFees { get; set; } = [];
    public decimal TotalSessionFee => MonthlyFees.Sum(m => m.TotalFee);
    public decimal TotalPaid => MonthlyFees.Sum(m => m.PaidAmount);
    public decimal TotalDue => MonthlyFees.Sum(m => m.DueAmount);
    public List<MonthlyFeeBreakdownItem> UnpaidMonths => MonthlyFees.Where(m => m.Status != "Paid").ToList();
}

public class MultiMonthPaymentRequest
{
    public List<int> SelectedMonthIndices { get; set; } = [];
    public string? PaymentMethod { get; set; } = "Razorpay";
    public string? Notes { get; set; }
}
