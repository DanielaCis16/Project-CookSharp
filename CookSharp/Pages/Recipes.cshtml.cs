using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Data.Sqlite;
using System.Collections.Generic;

namespace CookSharp.Pages
{
    public class RecipesModel : PageModel
    {
        //Store the selected recipe ID from form submissions
        [BindProperty]
        public int SelectedRecipeId {get; set;}

        //List that will hold all recipes for the dropdown selection
        public List<SelectListItem> RecipeList {get; set;}

        //Property that will store the currently selected recipe object
        public Recipe SelectedRecipe {get; set;}

        //Handles HTTP GET requests to the page - loads list of recipes
        public void OnGet()
        {
            LoadRecipeList();
        }

        //Handle HTTP POST requests - loads recipe list and retrieves the selected recipe's details
        public IActionResult OnPost()
        {
            LoadRecipeList();
            if (SelectedRecipeId != 0)
            {
                SelectedRecipe = GetRecipeById(SelectedRecipeId);
            }
            return Page();
        }

        //Helper method that loads the list of recipes from the SQLite database
        //for displaying in a dropdown menu
        private void LoadRecipeList()
        {
            RecipeList = new List<SelectListItem>();
            using (var connection = new SqliteConnection("Data Source=CookSharp.db"))
            {
                connection.Open();
                var command = connection.CreateCommand();
                command.CommandText = "SELECT recipe_id, name FROM Recipe";
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        RecipeList.Add(new SelectListItem
                        {
                            Value = reader.GetInt32(0).ToString(), // recipe_id
                            Text = reader.GetString(1)             // recipe name
                        });
                    }
                }
            }
        }

    //Helper method that retrieves a specific recipe by its ID from the database
    //Returns all details of the recipe
    private Recipe GetRecipeById(int id)
    {
        using (var connection = new SqliteConnection("Data Source=CookSharp.db"))
        {
            connection.Open();
            var command = connection.CreateCommand();
            command.CommandText = @"
                SELECT r.recipe_id, r.name, r.instructions, c.name AS cuisine_name,
                   r.servings, r.total_cooking_time,
                   i.name AS ingredient_name, rd.quantity, rd.unit
                FROM Recipe r
                LEFT JOIN Cuisine c ON r.cuisine_id = c.cuisine_id
                LEFT JOIN RecipeDetails rd ON r.recipe_id = rd.recipe_id
                LEFT JOIN Ingredients i ON rd.ingredient_id = i.ingredient_id
                WHERE r.recipe_id = @Id";
            command.Parameters.AddWithValue("@Id", id);

            Recipe recipe = null;
            using (var reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    if (recipe == null)
                    {
                        recipe = new Recipe
                        {
                            Id = reader.GetInt32(0),
                            Name = reader.GetString(1),
                            Instructions = reader.IsDBNull(2) ? "" : reader.GetString(2),
                            Cuisine = reader.IsDBNull(3) ? "" : reader.GetString(3),
                            Servings = reader.IsDBNull(4) ? 0 : reader.GetInt32(4),
                            Time = reader.IsDBNull(5) ? 0 : reader.GetInt32(5),
                            Ingredients = new List<RecipeIngredient>()
                        };
                    }
                    if (!reader.IsDBNull(6)) // ingredient_name
                    {
                        recipe.Ingredients.Add(new RecipeIngredient
                        {
                            Name = reader.GetString(6),
                            Quantity = reader.GetInt32(7),
                            Unit = reader.GetString(8)
                        });
                    }
                }
            }
            return recipe;
        }                   
    }

    // Simple model class representing a recipe entry
    public class Recipe
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Instructions { get; set; }
        public string Cuisine { get; set; }
        public int Servings { get; set; }
        public int Time { get; set; }
        public List<RecipeIngredient> Ingredients { get; set; } = new();
    }
    public class RecipeIngredient
    {
        public string Name { get; set; }
        public int Quantity { get; set; }
        public string Unit { get; set; }
    }
}
}
