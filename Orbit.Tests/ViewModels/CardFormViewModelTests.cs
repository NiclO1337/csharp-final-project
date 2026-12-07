using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.DependencyInjection;
using Orbit.Models;
using Orbit.ViewModels;

namespace Orbit.Tests.ViewModels;

// The §6 validation rules. Validator runs the attributes first and Validate() only when they pass, like MVC does
public class CardFormViewModelTests
{
    // The same localizer the app uses (it needs logging, which the app registers by itself)
    private static readonly IServiceProvider _services = new ServiceCollection()
        .AddLogging()
        .AddLocalization(options => options.ResourcesPath = SharedResource.ResourcesPath)
        .BuildServiceProvider();

    private static CardFormViewModel Choice(string answer, params string?[] wrongOptions) => new()
    {
        Type = CardType.MultipleChoice,
        Question = "Which planet has the most moons?",
        Answer = answer,
        WrongOptions = [.. wrongOptions],
    };

    // The fields that got an error, e.g. ["Question"] or ["WrongOptions[2]"]
    private static string[] InvalidFields(CardFormViewModel model)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(model, new ValidationContext(model, _services, null), results, validateAllProperties: true);
        return [.. results.SelectMany(result => result.MemberNames)];
    }

    [Fact]
    public void Validate_TypedAnswer_IsValid()
    {
        var model = new CardFormViewModel { Question = "What is the closest star?", Answer = "The Sun" };

        Assert.Empty(InvalidFields(model));
    }

    [Theory]
    [InlineData("", "The Sun", "Question")]
    [InlineData("   ", "The Sun", "Question")]   // only spaces counts as empty
    [InlineData("What is the closest star?", "", "Answer")]
    public void Validate_EmptyText_IsInvalid(string question, string answer, string expectedField)
    {
        var model = new CardFormViewModel { Question = question, Answer = answer };

        Assert.Equal([expectedField], InvalidFields(model));
    }

    [Theory]
    [InlineData(300, 150, new string[0])]
    [InlineData(301, 150, new[] { "Question" })]
    [InlineData(300, 151, new[] { "Answer" })]
    public void Validate_TextLength_AtMostTheColumnSize(int questionLength, int answerLength, string[] expectedFields)
    {
        var model = new CardFormViewModel { Question = new string('q', questionLength), Answer = new string('a', answerLength) };

        Assert.Equal(expectedFields, InvalidFields(model));
    }

    [Fact]
    public void Validate_TypedAnswerWithOptionsFilledIn_IsValidAndDropsThem()
    {
        // The user filled in options, then switched back to a typed answer
        var model = new CardFormViewModel { Question = "Question?", Answer = "Saturn", WrongOptions = ["Saturn", "Saturn"] };

        Assert.Empty(InvalidFields(model));
        Assert.Empty(model.ToInput().WrongOptions);
    }

    [Fact]
    public void Validate_UnknownType_IsInvalid()
    {
        var model = new CardFormViewModel { Type = (CardType)7, Question = "Question?", Answer = "Answer" };

        Assert.Equal(["Type"], InvalidFields(model));
    }

    [Fact]
    public void Validate_MultipleChoiceWithOneOption_IsValid()
    {
        Assert.Empty(InvalidFields(Choice("Saturn", "Jupiter", null, null, null, null)));
    }

    [Theory]
    [InlineData]                                // no fields at all
    [InlineData(null, "", "   ", null, null)]   // only empty fields
    public void Validate_MultipleChoiceWithoutOptions_IsInvalid(params string?[] wrongOptions)
    {
        Assert.Equal(["WrongOptions"], InvalidFields(Choice("Saturn", wrongOptions)));
    }

    [Fact]
    public void Validate_MoreFieldsThanTheForm_IsInvalid()
    {
        Assert.Equal(["WrongOptions"], InvalidFields(Choice("Saturn", "A", "B", "C", "D", "E", "F")));
    }

    [Theory]
    [InlineData("Saturn")]
    [InlineData("saturn")]       // letter case is ignored
    [InlineData("  SATURN  ")]   // and spaces around it
    public void Validate_OptionSameAsAnswer_MarksThatField(string option)
    {
        Assert.Equal(["WrongOptions[1]"], InvalidFields(Choice("Saturn", "Jupiter", option, "Mars")));
    }

    [Fact]
    public void Validate_DuplicateOption_MarksTheSecond()
    {
        Assert.Equal(["WrongOptions[2]"], InvalidFields(Choice("Saturn", "Mars", null, "MARS")));
    }

    [Theory]
    [InlineData(150, new string[0])]
    [InlineData(151, new[] { "WrongOptions[0]" })]
    public void Validate_OptionLength_AtMostTheColumnSize(int length, string[] expectedFields)
    {
        Assert.Equal(expectedFields, InvalidFields(Choice("Saturn", new string('x', length))));
    }

    [Fact]
    public void ToInput_MultipleChoice_TrimsAndSkipsEmptyFieldsInOrder()
    {
        var model = Choice("  Saturn ", null, " Mars ", "", "Jupiter", null);
        model.Question = "  Which planet has the most moons?  ";

        var input = model.ToInput();

        Assert.Equal("Which planet has the most moons?", input.Question);
        Assert.Equal("Saturn", input.Answer);
        Assert.Equal(["Mars", "Jupiter"], input.WrongOptions);
    }

    [Fact]
    public void FromCard_SavedMultipleChoiceCard_OptionsInSavedOrderThenEmptyFields()
    {
        var card = new Card { UserId = "user", Type = CardType.MultipleChoice, Question = "Question?", Answer = "Saturn" };
        card.Options.Add(new CardOption { Text = "Mars", SortOrder = 1 });
        card.Options.Add(new CardOption { Text = "Jupiter", SortOrder = 0 });

        var model = CardFormViewModel.FromCard(card);

        Assert.Equal(CardType.MultipleChoice, model.Type);
        Assert.Equal(["Jupiter", "Mars", null, null, null], model.WrongOptions);
    }

    [Fact]
    public void Empty_NewForm_HasOneFieldPerAllowedOption()
    {
        Assert.Equal(CardFormViewModel.MaxWrongOptions, CardFormViewModel.Empty().WrongOptions.Count);
    }
}
