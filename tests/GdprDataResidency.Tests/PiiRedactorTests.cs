namespace GdprDataResidency.Tests;

public class PiiRedactorTests
{
    [Fact]
    public void Null_and_empty_become_empty()
    {
        Assert.Equal(string.Empty, PiiRedactor.Redact(null));
        Assert.Equal(string.Empty, PiiRedactor.Redact(string.Empty));
    }

    [Theory]
    [InlineData("ada@lab.example")]
    [InlineData("Ada.Lovelace+lab@Example.co.uk")]
    [InlineData("ada@company.com.au")]
    public void Redacts_email(string email)
    {
        var redacted = PiiRedactor.Redact($"Contact {email} today.");

        Assert.Equal($"Contact {PiiRedactor.EmailToken} today.", redacted);
        Assert.DoesNotContain("@", redacted);
    }

    [Fact]
    public void Plus_address_stays_one_email()
    {
        Assert.Equal(PiiRedactor.EmailToken, PiiRedactor.Redact("user+61412345678@lab.example"));
    }

    [Theory]
    [InlineData("+61412345678")]
    [InlineData("+61 412 345 678")]
    [InlineData("+61 2 9876 5432")]
    [InlineData("(02) 9876 5432")]
    [InlineData("0412 345 678")]
    [InlineData("+1 (555) 123-4567")]
    [InlineData("555-123-4567")]
    [InlineData("+33 1 23 45 67 89")]
    public void Redacts_phone(string phone)
    {
        Assert.Equal($"Call {PiiRedactor.PhoneToken}.", PiiRedactor.Redact($"Call {phone}."));
    }

    [Theory]
    [InlineData("shipped 2026-12-10")]
    [InlineData("id 123456789012")]
    [InlineData("ticket 10-20-30-40")]
    [InlineData("pin 12-34-56")]
    public void Leaves_dates_and_short_or_bare_numbers(string text)
    {
        Assert.Equal(text, PiiRedactor.Redact(text));
    }

    [Fact]
    public void Redacts_both_and_is_idempotent()
    {
        const string input = "ada@lab.example rang +61 412 345 678 about order 123456789012";
        var expected = $"{PiiRedactor.EmailToken} rang {PiiRedactor.PhoneToken} about order 123456789012";

        var once = PiiRedactor.Redact(input);

        Assert.Equal(expected, once);
        Assert.Equal(once, PiiRedactor.Redact(once));
    }
}
