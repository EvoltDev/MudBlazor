#nullable enable

using System.Globalization;
using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using NUnit.Framework;

namespace MudBlazor.UnitTests.Components
{
    /// <summary>
    /// Evolt fork: a comma and a dot are both accepted as the decimal separator, whatever the field's culture is.
    /// </summary>
    [TestFixture]
    public class EvoltNumericFieldSeparatorTests : BunitTest
    {
        private static readonly string[] _languages = ["bs", "hr", "sl", "en"];

        // Culture parameter set, Format parameter
        private static readonly (bool HasCulture, string? Format)[] _setups =
        [
            (false, null), (false, "0.##"), (true, null), (true, "N2"), (true, "F2"), (true, "0.00"), (true, "N8")
        ];

        private CultureInfo _culture = null!;
        private CultureInfo _uiCulture = null!;

        [SetUp]
        public void RememberCulture()
        {
            _culture = CultureInfo.CurrentCulture;
            _uiCulture = CultureInfo.CurrentUICulture;
        }

        [TearDown]
        public void RestoreCulture()
        {
            CultureInfo.CurrentCulture = _culture;
            CultureInfo.CurrentUICulture = _uiCulture;
        }

        private static IEnumerable<TestCaseData> DecimalInputs()
        {
            (string Text, decimal Value)[] inputs =
            [
                ("12,50", 12.50m), ("12.50", 12.50m), ("0,5", 0.5m), ("0.5", 0.5m), (",5", 0.5m), (".5", 0.5m),
                ("0.125", 0.125m), ("0,125", 0.125m), ("-12,50", -12.50m), ("-12.50", -12.50m), ("1250", 1250m),
                ("1.234,50", 1234.50m), ("1,234.50", 1234.50m), ("1.234.567", 1234567m), ("1,234,567", 1234567m),
                ("1.234.567,89", 1234567.89m), ("1,234,567.89", 1234567.89m), ("43.85640001", 43.85640001m)
            ];

            return from language in _languages
                   from setup in _setups
                   from input in inputs
                   select new TestCaseData(language, setup.HasCulture, setup.Format, input.Text, input.Value);
        }

        [TestCaseSource(nameof(DecimalInputs))]
        public async Task CommaAndDotAreBothDecimalSeparators(string language, bool hasCulture, string? format, string text, decimal expected)
        {
            var field = RenderField<decimal>(language, hasCulture, format);

            await EnterAsync(field, text);

            field.Instance.ConversionError.Should().BeFalse();
            field.Instance.ReadValue.Should().Be(expected);
        }

        [TestCase("bs", false, null, "1.234", "1.234")]
        [TestCase("bs", false, null, "1,234", "1.234")]
        [TestCase("bs", true, null, "1.234", "1234")]
        [TestCase("bs", true, "N2", "1.234", "1234")]
        [TestCase("bs", true, "N2", "1,234", "1.234")]
        [TestCase("hr", true, "N2", "1.234", "1234")]
        [TestCase("sl", true, "N2", "1.234", "1234")]
        [TestCase("en", false, null, "1.234", "1.234")]
        [TestCase("en", false, null, "1,234", "1234")]
        [TestCase("en", true, "N2", "1,234", "1234")]
        public async Task ThreeDigitsAreReadTheWayTheFieldDisplaysThem(string language, bool hasCulture, string? format, string text, string expected)
        {
            var field = RenderField<decimal>(language, hasCulture, format);

            await EnterAsync(field, text);

            field.Instance.ReadValue.Should().Be(decimal.Parse(expected, CultureInfo.InvariantCulture));
        }

        [Test]
        public async Task UnclearInputIsAnError(
            [Values("bs", "en")] string language,
            [Values] bool hasCulture,
            [Values("1.2.3", "1,2,3", "1.23.456", "12,50,00")] string text)
        {
            var field = RenderField<decimal?>(language, hasCulture, null);

            await EnterAsync(field, text);

            field.Instance.ConversionError.Should().BeTrue();
            field.Instance.HasErrors.Should().BeTrue();
            field.Instance.ReadValue.Should().BeNull();
        }

        [Test]
        public async Task WholeNumberFieldRejectsFractions(
            [ValueSource(nameof(_languages))] string language,
            [Values] bool hasCulture,
            [Values("12,5", "12.5", "12,50")] string text)
        {
            var field = RenderField<int?>(language, hasCulture, null);

            await EnterAsync(field, text);

            field.Instance.ConversionError.Should().BeTrue();
        }

        [Test]
        public async Task WholeNumberFieldReadsThousands(
            [ValueSource(nameof(_languages))] string language,
            [Values] bool hasCulture,
            [Values("1.000", "1,000", "1000")] string text)
        {
            var field = RenderField<int?>(language, hasCulture, null);

            await EnterAsync(field, text);

            field.Instance.ConversionError.Should().BeFalse();
            field.Instance.ReadValue.Should().Be(1000);
        }

        [Test]
        public async Task FormattedValueCanBeEditedInTheMiddle()
        {
            var field = RenderField<decimal>("bs", true, "N2");

            // a digit typed into "1.234,50"
            await EnterAsync(field, "1.2345,50");

            field.Instance.ReadValue.Should().Be(12345.50m);
            field.Instance.ReadText.Should().Be("12.345,50");
        }

        [Test]
        public void DisplayedTextReadsBackAsBefore(
            [ValueSource(nameof(_languages))] string language,
            [Values(null, "N0", "N2", "N8", "F2", "0.00", "0.##", "0.000000", "#,0.######")] string? format,
            [Values] bool invariant,
            [Values("0", "0.5", "9.242", "12.5", "123.456", "999.999", "1234", "1234.5678", "-1234.5", "1234567.891", "43.85640001")] string number)
        {
            SetLanguage(language);
            var culture = invariant ? CultureInfo.InvariantCulture : CultureInfo.CurrentCulture;
            var original = new DefaultConverter<decimal> { Culture = () => culture, Format = () => format };
            var converter = new NumericInputConverter<decimal> { Culture = () => culture, Format = () => format };
            var displayed = original.Convert(decimal.Parse(number, CultureInfo.InvariantCulture));

            converter.ConvertBack(displayed).Should().Be(original.ConvertBack(displayed));
        }

        [Test]
        public async Task BlurWithoutTypingKeepsHiddenDecimals([ValueSource(nameof(_languages))] string language)
        {
            var changes = 0;
            SetLanguage(language);
            var field = Context.Render<MudNumericField<decimal>>(parameters => parameters
                .Add(x => x.Culture, CultureInfo.CurrentCulture)
                .Add(x => x.Format, "N2")
                .Add(x => x.Value, 1234.5678m)
                .Add(x => x.ValueChanged, _ => changes++));

            await field.Find("input").BlurAsync(new FocusEventArgs());

            field.Instance.ReadValue.Should().Be(1234.5678m);
            changes.Should().Be(0);
        }

        [Test]
        public async Task LimitsApplyToTheParsedValue()
        {
            SetLanguage("bs");
            var field = Context.Render<MudNumericField<decimal>>(parameters => parameters.Add(x => x.Min, 0m).Add(x => x.Max, 100m));

            await EnterAsync(field, "12,50");
            field.Instance.ReadValue.Should().Be(12.50m);

            await EnterAsync(field, "100,50");
            field.Instance.ReadValue.Should().Be(100m);
        }

        [Test]
        public async Task ImmediateFieldReadsTheCommaWhileTyping()
        {
            SetLanguage("bs");
            var field = Context.Render<MudNumericField<decimal>>(parameters => parameters.Add(x => x.Immediate, true));

            foreach (var (text, value) in new[] { ("1", 1m), ("12", 12m), ("12,", 12m), ("12,5", 12.5m), ("12,50", 12.5m) })
            {
                await field.Find("input").InputAsync(text);
                field.Instance.ReadValue.Should().Be(value);
            }
        }

        [TestCase("bs", "12,50")]
        [TestCase("bs", "12.50")]
        [TestCase("en", "12,50")]
        [TestCase("en", "12.50")]
        public async Task NullCultureReadsAsTheCurrentCulture(string language, string text)
        {
            SetLanguage(language);
            var field = Context.Render<MudNumericField<double?>>(parameters => parameters.Add(x => x.Culture, null!));

            await EnterAsync(field, text);

            field.Instance.ConversionError.Should().BeFalse();
            field.Instance.ReadValue.Should().Be(12.5);
        }

        [Test]
        public async Task OtherGroupSeparatorsAreLeftToTheCulture()
        {
            // French groups with a space, so a single dot can only be a decimal separator.
            var field = RenderField<decimal>("fr-FR", true, "N2");

            await EnterAsync(field, "1.234");

            field.Instance.ReadValue.Should().Be(1.234m);
        }

        private static void SetLanguage(string language) =>
            CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = new CultureInfo(language);

        private IRenderedComponent<MudNumericField<T>> RenderField<T>(string language, bool hasCulture, string? format)
        {
            SetLanguage(language);
            return Context.Render<MudNumericField<T>>(parameters =>
            {
                if (hasCulture)
                {
                    parameters.Add(x => x.Culture, CultureInfo.CurrentCulture);
                }

                if (format is not null)
                {
                    parameters.Add(x => x.Format, format);
                }
            });
        }

        private static async Task EnterAsync<T>(IRenderedComponent<MudNumericField<T>> field, string text)
        {
            await field.Find("input").ChangeAsync(text);
            await field.Find("input").BlurAsync(new FocusEventArgs());
        }
    }
}
