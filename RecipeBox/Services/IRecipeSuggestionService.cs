namespace RecipeBox.Services
{
    public interface IRecipeSuggestionService
    {
        Task<RecipeSuggestionResult?> SuggestAsync(
            string title,
            string ingredients,
            Dictionary<int, string> categories);
    }
}