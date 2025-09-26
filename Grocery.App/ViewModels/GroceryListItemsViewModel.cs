using System;
using CommunityToolkit.Mvvm.Input;
using Grocery.Core.Models;
}
using IntelliJ.Lang.Annotations;


[RelayCommand]
public Task Search(string text)
{
    _searchText = (text ?? string.Empty).ToLowerInvariant();
    GetAvailableProducts();
    return Task.CompletedTask;
}


public async Task Load(int groceryListId)
{
    try
    {
        IsBusy = true;
        MyGroceryListItems.Clear();


        var items = _groceryListItemsService.GetAll()?.Where(i => i.GroceryListId == groceryListId) ?? Enumerable.Empty<GroceryListItem>();


        foreach (var item in items)
            MyGroceryListItems.Add(item);


        GetAvailableProducts();
    }
    catch (Exception ex)
    {
        MyMessage = $"Error loading items: {ex.Message}";
    }
    finally
    {
        IsBusy = false;
    }
}


[RelayCommand]
public Task AddProduct(Product product)
{
    if (product == null || GroceryList == null) return Task.CompletedTask;


    var newItem = new GroceryListItem
    {
        ProductId = product.Id,
        Quantity = 1,
        GroceryListId = GroceryList.Id
    };


    _groceryListItemsService.Add(newItem);
    MyGroceryListItems.Add(newItem);
    GetAvailableProducts();


    return Task.CompletedTask;
}


[RelayCommand]
public Task RemoveItem(GroceryListItem item)
{
    if (item == null) return Task.CompletedTask;
    _groceryListItemsService.Delete(item.Id);
    MyGroceryListItems.Remove(item);
    GetAvailableProducts();
    return Task.CompletedTask;
}


[RelayCommand]
public Task ChangeColor()
{
    IsHighlighted = !IsHighlighted;
    return Task.CompletedTask;
}
}
}