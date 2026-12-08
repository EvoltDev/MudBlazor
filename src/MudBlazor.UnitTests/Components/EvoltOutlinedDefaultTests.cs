using AwesomeAssertions;
using Bunit;
using MudBlazor.UnitTests.TestComponents.DataGrid;
using NUnit.Framework;

namespace MudBlazor.UnitTests.Components
{
    /// <summary>
    /// Evolt fork: inputs and pickers default to <see cref="Variant.Outlined"/>, compact grid filters and pagers keep
    /// the underline, and disabled or read-only outlined fields are marked so they can be drawn dashed.
    /// </summary>
    [TestFixture]
    public class EvoltOutlinedDefaultTests : BunitTest
    {
        [Test]
        public void InputsAndPickersAreOutlinedByDefault()
        {
            Context.Render<MudTextField<string>>().FindAll(".mud-input-outlined").Should().HaveCount(1);
            Context.Render<MudNumericField<int>>().FindAll(".mud-input-outlined").Should().HaveCount(1);
            Context.Render<MudSelect<string>>().FindAll(".mud-input-outlined").Should().HaveCount(1);
            Context.Render<MudAutocomplete<string>>().FindAll(".mud-input-outlined").Should().HaveCount(1);
            Context.Render<MudDatePicker>().FindAll(".mud-input-outlined").Should().HaveCount(1);
            Context.Render<MudTimePicker>().FindAll(".mud-input-outlined").Should().HaveCount(1);
            Context.Render<MudDateRangePicker>().FindAll(".mud-input-outlined").Should().HaveCount(1);
        }

        [Test]
        public void ExplicitVariantStillWins()
        {
            var comp = Context.Render<MudTextField<string>>(parameters => parameters.Add(p => p.Variant, Variant.Text));

            comp.FindAll(".mud-input-outlined").Should().BeEmpty();
            comp.FindAll(".mud-input-text").Should().HaveCount(1);
        }

        [Test]
        public void GridFilterRowAndPagerKeepTheUnderline()
        {
            var filterRow = Context.Render<DataGridPreloadFilterRowTest>();
            filterRow.FindAll("thead .mud-input").Should().NotBeEmpty();
            filterRow.FindAll("thead .mud-input-outlined").Should().BeEmpty();

            var pager = Context.Render<DataGridPaginationTest>();
            pager.FindAll(".mud-table-pagination .mud-input").Should().NotBeEmpty();
            pager.FindAll(".mud-table-pagination .mud-input-outlined").Should().BeEmpty();
        }

        [Test]
        public void DisabledAndReadOnlyFieldsAreMarked()
        {
            Context.Render<MudTextField<string>>(parameters => parameters.Add(p => p.Disabled, true))
                .FindAll(".mud-input-outlined.mud-disabled").Should().HaveCount(1);
            Context.Render<MudTextField<string>>(parameters => parameters.Add(p => p.ReadOnly, true))
                .FindAll(".mud-input-outlined.mud-input-readonly").Should().HaveCount(1);
        }

        [Test]
        public void EditableSelectAndPickerDoNotLookReadOnly()
        {
            // Both make their inner text box read-only for their own reasons; that must not show as read-only.
            Context.Render<MudSelect<string>>().FindAll(".mud-input-readonly").Should().BeEmpty();
            Context.Render<MudDatePicker>().FindAll(".mud-input-readonly").Should().BeEmpty();
            Context.Render<MudDateRangePicker>().FindAll(".mud-input-readonly").Should().BeEmpty();

            Context.Render<MudSelect<string>>(parameters => parameters.Add(p => p.ReadOnly, true))
                .FindAll(".mud-input-readonly").Should().HaveCount(1);
            Context.Render<MudDatePicker>(parameters => parameters.Add(p => p.ReadOnly, true))
                .FindAll(".mud-input-readonly").Should().HaveCount(1);
        }

        [Test]
        public void ReadOnlyEditableDateRangeCannotBeTyped()
        {
            var comp = Context.Render<MudDateRangePicker>(parameters => parameters
                .Add(p => p.Editable, true)
                .Add(p => p.ReadOnly, true));

            comp.FindAll(".mud-input-readonly").Should().HaveCount(1);
            var inputs = comp.FindAll("input");
            inputs.Should().HaveCount(2);
            inputs.Should().OnlyContain(input => input.HasAttribute("readonly"));
        }

        [Test]
        public void ReadOnlyMaskedFieldIsMarked()
        {
            Context.Render<MudTextField<string>>(parameters => parameters
                    .Add(p => p.Mask, new PatternMask("0000"))
                    .Add(p => p.ReadOnly, true))
                .FindAll(".mud-input-outlined.mud-input-readonly").Should().HaveCount(1);
            Context.Render<MudTextField<string>>(parameters => parameters.Add(p => p.Mask, new PatternMask("0000")))
                .FindAll(".mud-input-readonly").Should().BeEmpty();
        }

        [Test]
        public void InputDisabledByItsFormIsMarked()
        {
            var comp = Context.Render<MudForm>(parameters => parameters
                .Add(p => p.Disabled, true)
                .AddChildContent<MudInput<string>>(input => input.Add(p => p.Variant, Variant.Outlined)));

            comp.Find("input").HasAttribute("disabled").Should().BeTrue();
            comp.FindAll(".mud-input-outlined.mud-disabled").Should().HaveCount(1);
        }

        [Test]
        public void ReadOnlyAppearanceOverridesEveryFieldType()
        {
            Context.Render<MudTextField<string>>(parameters => parameters.Add(p => p.ReadOnlyAppearance, true))
                .FindAll(".mud-input-readonly").Should().HaveCount(1);
            Context.Render<MudNumericField<int>>(parameters => parameters.Add(p => p.ReadOnlyAppearance, true))
                .FindAll(".mud-input-readonly").Should().HaveCount(1);
            Context.Render<MudAutocomplete<string>>(parameters => parameters.Add(p => p.ReadOnlyAppearance, true))
                .FindAll(".mud-input-readonly").Should().HaveCount(1);
            Context.Render<MudSelect<string>>(parameters => parameters.Add(p => p.ReadOnlyAppearance, true))
                .FindAll(".mud-input-readonly").Should().HaveCount(1);

            // And the other way round: a read-only field can be told not to look read-only.
            Context.Render<MudNumericField<int>>(parameters => parameters
                    .Add(p => p.ReadOnly, true)
                    .Add(p => p.ReadOnlyAppearance, false))
                .FindAll(".mud-input-readonly").Should().BeEmpty();
        }
    }
}
