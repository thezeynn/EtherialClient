using System.Collections.Generic;

namespace AtelierClothingClient.RPSystem.Bank
{
    public class BankTransactionDto
    {
        public int Type;
        public string Title;
        public string Description;
        public decimal Amount;
        public decimal BalanceAfter;
        public string Timestamp;
    }

    public class BankRecipientDto
    {
        public ulong SteamId;
        public string FullName;
        public string Iban;
        public string Job;
    }

    public class BankAccountSnapshot
    {
        public string FullName = "-";
        public string Iban = "TR-000000";
        public string Job = "Sivil";
        public decimal Bank;
        public decimal Cash;
        public int CreditScore = 700;
        public decimal DailyTransferUsed;
        public decimal DailyTransferLimit = 50000m;
        public decimal TransferFeeRate = 0.02m;
        public decimal Salary = 150m;
        public int PaydayMinutes = 20;
        public decimal MinNote = 5m;
        public decimal BaseMaxLoan = 50000m;
        public decimal LoanInterestRate = 0.15m;
        public int LoanInstallments = 5;
        public decimal MaxEligibleLoan = 25000m;

        public bool HasActiveLoan;
        public decimal LoanRemainingDebt;
        public decimal LoanInstallmentAmount;
        public int LoanRemainingInstallments;

        public readonly List<BankRecipientDto> OnlineRecipients = new List<BankRecipientDto>();
        public readonly List<BankTransactionDto> Transactions = new List<BankTransactionDto>();
    }
}