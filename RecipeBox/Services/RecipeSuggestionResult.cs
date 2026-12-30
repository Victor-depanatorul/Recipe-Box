namespace RecipeBox.Services
{
    public class RecipeSuggestionResult
    {
        public List<string> Tags { get; set; } = [];

        public List<int> CategoryIds { get; set; } = [];
    }
}