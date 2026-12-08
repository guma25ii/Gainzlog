using GainzlogBackend.Dto;
using GainzlogBackend.Interfaces;
using GainzlogBackend.Models;

namespace GainzlogBackend.Services;

public class MealService : IMealService
{
    private readonly IMealRepository _repository;
    private readonly FoodService _foodservice;

    public MealService(IMealRepository repository, FoodService foodService)
    {
        _repository = repository;
        _foodservice = foodService;

    }

    public async Task<MealResponse> CreateMealAsync(CreateMealRequest createMealRequest)
    {
        var meal = new Meal
        {
            Name = createMealRequest.Name,
            CreatedAt = DateTime.UtcNow
        };
        var createdMeal = await _repository.CreateMealAsync(meal);

        var mealResponse = new MealResponse
        {
            Name = createdMeal.Name,
            Id = createdMeal.Id,
            CreatedAt = createdMeal.CreatedAt
        };
        return mealResponse;
    }

    public async Task<MealDetailResponse?> DeleteItemAsync(int mealId, int itemId)
    {
        var meal = await _repository.DeleteItemAsync(mealId, itemId);
        if (meal == null)
        {
            return null;
        }
        var deletedMeal = new MealDetailResponse
        {
            Id = meal.Id,
            Name = meal.Name,
            CreatedAt = meal.CreatedAt,
            Items = meal.Items.Select(i => new MealItemDto
            {
                Id = i.Id,
                FoodId = i.FoodId,
                Name = i.Name,
                Grams = i.Grams,
                Nutrition = i.Nutrition
            }).ToList()

        };
        return deletedMeal;
    }

    public async Task<MealResponse?> DeleteMealAsync(int mealId)
    {
        var meal = await _repository.DeleteMealAsync(mealId);
        if (meal == null)
        {
            return null;
        }
        var response = new MealResponse
        {
            Id = meal.Id,
            Name = meal.Name,
            CreatedAt = meal.CreatedAt,
        };
        return response;
    }
    public async Task<MealDetailResponse?> AddFoodToMealAsync(int mealId, AddFoodToMealRequest request)
    {
        var meal = await _repository.GetMealByIdAsync(mealId);
        if (meal == null)
        {
            return null;
        }
        var nutrients = await _foodservice.GetNutrition(request.FoodId);
        var foodName = await _foodservice.GetFoodName(request.FoodId);
        double factor = request.Grams / 100.0;

        var baseNutrition = new Nutrition
        {
            Protein = GetValue(nutrients, "Protein"),
            Fat = GetValue(nutrients, "Fett, totalt"),
            Carbs = GetValue(nutrients, "Kolhydrater, tillgängliga"),
            Calories = GetValue(nutrients, "Energi (kcal)")
        };

        var item = new MealItem
        {
            FoodId = request.FoodId,
            Name = foodName,
            Grams = request.Grams,
            BaseNutrition = baseNutrition,
            Nutrition = Scale(baseNutrition, factor)
        };

        meal.Items.Add(item);

        var updatedMeal = await _repository.UpdateMealAsync(meal);

        var newMeal = new MealDetailResponse
        {
            Id = updatedMeal.Id,
            Name = updatedMeal.Name,
            CreatedAt = updatedMeal.CreatedAt,
            Items = updatedMeal.Items.Select(i => new MealItemDto
            {
                Id = i.Id,
                FoodId = i.FoodId,
                Name = i.Name,
                Grams = i.Grams,
                Nutrition = i.Nutrition
            }).ToList()
        };
        return newMeal;

    }
    public async Task<MealDetailResponse?> UpdateGramsAsync(int mealId, int itemId, UpdateGramsRequest request)
    {
        var meal = await _repository.GetMealByIdAsync(mealId);
        if (meal == null)
        {
            return null;
        }
        var item = meal.Items.FirstOrDefault(i => i.Id == itemId);
        if (item == null)
        {
            return null;
        }
        item.Grams = request.Grams;
        double factor = request.Grams / 100.0;
        item.Nutrition = Scale(item.BaseNutrition, factor);

        var updatedMeal = await _repository.UpdateMealAsync(meal);

        var newMeal = new MealDetailResponse
        {
            Id = updatedMeal.Id,
            Name = updatedMeal.Name,
            CreatedAt = updatedMeal.CreatedAt,
            Items = updatedMeal.Items.Select(i => new MealItemDto
            {
                Id = i.Id,
                FoodId = i.FoodId,
                Name = i.Name,
                Grams = i.Grams,
                Nutrition = i.Nutrition
            }).ToList()
        };
        return newMeal;
    }

    private Nutrition Scale(Nutrition n, double factor)
    {
        return new Nutrition
        {
            Protein = n.Protein * factor,
            Fat = n.Fat * factor,
            Carbs = n.Carbs * factor,
            Calories = n.Calories * factor
        };
    }
    private double GetValue(List<Nutrient> nutrients, string name)
    {
        return nutrients
            .FirstOrDefault(n =>
                n.Name != null &&
                n.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
            ?.Value ?? 0;
    }

}
