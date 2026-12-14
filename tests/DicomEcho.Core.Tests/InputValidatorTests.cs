using DicomEcho.Core.Validation;

namespace DicomEcho.Core.Tests;

public sealed class InputValidatorTests
{
    [Theory]
    [InlineData("PACS")]
    [InlineData("A")]
    [InlineData("1234567890123456")]
    [InlineData("  STORESCP  ")]
    [InlineData("MY AE-TITLE_1.x")]
    public void ValidateAeTitle_Valid_ReturnsNull(string value) =>
        Assert.Null(InputValidator.ValidateAeTitle(value));

    [Theory]
    [InlineData(null, "required")]
    [InlineData("", "required")]
    [InlineData("    ", "required")]
    [InlineData("12345678901234567", "at most 16")]
    [InlineData("BAD\\AE", "backslash")]
    [InlineData("TAB\tAE", "printable ASCII")]
    [InlineData("ПАКС", "printable ASCII")]
    public void ValidateAeTitle_Invalid_ReturnsError(string? value, string expectedFragment) =>
        Assert.Contains(expectedFragment, InputValidator.ValidateAeTitle(value), StringComparison.Ordinal);

    [Theory]
    [InlineData("localhost")]
    [InlineData("pacs.hospital.local")]
    [InlineData("www.dicomserver.co.uk")]
    [InlineData("192.168.1.10")]
    [InlineData("::1")]
    [InlineData("[fe80::1]")]
    [InlineData(" pacs ")]
    public void ValidateHost_Valid_ReturnsNull(string value) =>
        Assert.Null(InputValidator.ValidateHost(value));

    [Theory]
    [InlineData(null, "required")]
    [InlineData("  ", "required")]
    [InlineData("my pacs", "spaces")]
    [InlineData("pacs_server!", "valid hostname")]
    [InlineData("http://pacs", "valid hostname")]
    public void ValidateHost_Invalid_ReturnsError(string? value, string expectedFragment) =>
        Assert.Contains(expectedFragment, InputValidator.ValidateHost(value), StringComparison.Ordinal);

    [Theory]
    [InlineData("1", 1)]
    [InlineData("104", 104)]
    [InlineData(" 11112 ", 11112)]
    [InlineData("65535", 65535)]
    public void ValidatePort_Valid_ReturnsNullAndValue(string value, int expected)
    {
        Assert.Null(InputValidator.ValidatePort(value, out var port));
        Assert.Equal(expected, port);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("0")]
    [InlineData("65536")]
    [InlineData("-1")]
    [InlineData("+104")]
    [InlineData("10 4")]
    [InlineData("abc")]
    public void ValidatePort_Invalid_ReturnsError(string? value) =>
        Assert.NotNull(InputValidator.ValidatePort(value, out _));

    [Theory]
    [InlineData("1", true)]
    [InlineData("120", true)]
    [InlineData("0", false)]
    [InlineData("121", false)]
    public void ValidateTimeout_Range(string value, bool valid) =>
        Assert.Equal(valid, InputValidator.ValidateTimeout(value, out _) is null);

    [Theory]
    [InlineData(" pacs ", "pacs")]
    [InlineData("[::1]", "::1")]
    [InlineData(null, "")]
    public void NormalizeHost_TrimsSpacesAndBrackets(string? value, string expected) =>
        Assert.Equal(expected, InputValidator.NormalizeHost(value));
}
