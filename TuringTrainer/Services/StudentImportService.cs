using System.Net.Mail;
using ClosedXML.Excel;
using TuringTrainer.Models;

namespace TuringTrainer.Services;

public class StudentImportService
{
    private static readonly string[] RequiredColumns =
    {
        "email", "password", "first_name", "middle_initial", "last_name",
        "class", "sport", "body_weight", "back_squat", "bench_press", "deadlift"
    };

    public List<AthleteImportRow> ReadExcelRows(Stream stream)
    {
        using var workbook = new XLWorkbook(stream);
        var sheet = workbook.Worksheet(1);
        var header = sheet.FirstRowUsed() ?? throw new InvalidOperationException("The spreadsheet is empty.");
        var columns = header.CellsUsed()
            .ToDictionary(cell => cell.GetString().Trim().ToLowerInvariant(), cell => cell.Address.ColumnNumber);

        var missing = RequiredColumns.Where(column => !columns.ContainsKey(column)).ToList();
        if (missing.Count > 0)
            throw new InvalidOperationException("Missing required column(s): " + string.Join(", ", missing));

        var lastRow = sheet.LastRowUsed();
        if (lastRow == null)
            return new List<AthleteImportRow>();
        if (lastRow.RowNumber() - header.RowNumber() > 5000)
            throw new InvalidOperationException("Please use a spreadsheet with at most 5,000 athletes.");

        var rows = new List<AthleteImportRow>();
        for (int rowNumber = header.RowNumber() + 1; rowNumber <= lastRow.RowNumber(); rowNumber++)
        {
            var row = new AthleteImportRow
            {
                Email = Cell(columns, sheet, rowNumber, "email"),
                Password = Cell(columns, sheet, rowNumber, "password"),
                FirstName = Cell(columns, sheet, rowNumber, "first_name"),
                MiddleInitial = Cell(columns, sheet, rowNumber, "middle_initial"),
                LastName = Cell(columns, sheet, rowNumber, "last_name"),
                ClassName = Cell(columns, sheet, rowNumber, "class"),
                SportName = Cell(columns, sheet, rowNumber, "sport")
            };
            row.BodyWeight = ParseDecimal(Cell(columns, sheet, rowNumber, "body_weight"));
            row.BackSquat = ParseDecimal(Cell(columns, sheet, rowNumber, "back_squat"));
            row.BenchPress = ParseDecimal(Cell(columns, sheet, rowNumber, "bench_press"));
            row.Deadlift = ParseDecimal(Cell(columns, sheet, rowNumber, "deadlift"));
            rows.Add(row);
        }
        return rows;
    }

    public List<AthleteImportRow> ValidateRows(IEnumerable<AthleteImportRow> rows)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var row in rows)
        {
            var errors = new List<string>();
            row.Email = row.Email.Trim();
            if (!MailAddress.TryCreate(row.Email, out var address) || address.Address != row.Email || !address.Host.Contains('.'))
                errors.Add("invalid email");
            else if (!seen.Add(row.Email))
                errors.Add("duplicate email");
            if (string.IsNullOrWhiteSpace(row.Password) || row.Password.Length < 6) errors.Add("password must be at least 6 characters");
            if (string.IsNullOrWhiteSpace(row.FirstName)) errors.Add("first_name is required");
            if (string.IsNullOrWhiteSpace(row.LastName)) errors.Add("last_name is required");
            if (row.MiddleInitial.Length > 1) errors.Add("middle_initial must be one character");
            if (string.IsNullOrWhiteSpace(row.ClassName)) errors.Add("class is required");
            if (string.IsNullOrWhiteSpace(row.SportName)) errors.Add("sport is required");
            if (row.BodyWeight <= 0 || row.BodyWeight > 1500) errors.Add("body_weight must be between 0 and 1500");
            if (row.BackSquat <= 0 || row.BackSquat > 10000) errors.Add("back_squat is invalid");
            if (row.BenchPress <= 0 || row.BenchPress > 10000) errors.Add("bench_press is invalid");
            if (row.Deadlift <= 0 || row.Deadlift > 10000) errors.Add("deadlift is invalid");
            row.ValidationMessage = string.Join(", ", errors);
        }
        return rows.ToList();
    }

    private static string Cell(Dictionary<string, int> columns, IXLWorksheet sheet, int row, string name) =>
        sheet.Cell(row, columns[name]).GetString().Trim();

    private static decimal ParseDecimal(string value) => decimal.TryParse(value, out var result) ? result : 0;

    public List<string> ReadExcel(Stream stream)
    {
        using var workbook = new XLWorkbook(stream);
        var sheet = workbook.Worksheet(1);
        var header = sheet.FirstRowUsed();
        if (header == null)
        {
            throw new InvalidOperationException("The spreadsheet is empty.");
        }

        int emailColumn = 0;
        foreach (var cell in header.CellsUsed())
        {
            if (cell.GetString().Trim().Equals("email", StringComparison.OrdinalIgnoreCase))
            {
                emailColumn = cell.Address.ColumnNumber;
            }
        }
        if (emailColumn == 0)
        {
            throw new InvalidOperationException("The first used row must contain an email column header.");
        }

        var emails = new List<string>();
        var lastRow = sheet.LastRowUsed();
        if (lastRow == null)
        {
            return emails;
        }
        if (lastRow.RowNumber() > 5001)
        {
            throw new InvalidOperationException("Please use a spreadsheet with at most 5,000 rows.");
        }
        for (int row = header.RowNumber() + 1; row <= lastRow.RowNumber(); row++)
        {
            emails.Add(sheet.Cell(row, emailColumn).GetString());
        }
        return emails;
    }

    public List<string> Validate(IEnumerable<string> emails)
    {
        var preview = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string value in emails)
        {
            string email = value.Trim();
            if (email.Length == 0)
            {
                continue;
            }
            if (!MailAddress.TryCreate(email, out var address) || address.Address != email || !address.Host.Contains('.'))
            {
                preview.Add("Invalid: " + email);
            }
            else if (!seen.Add(email))
            {
                preview.Add("Duplicate: " + email);
            }
            else
            {
                preview.Add("Valid: " + email);
            }
        }
        return preview;
    }
}
