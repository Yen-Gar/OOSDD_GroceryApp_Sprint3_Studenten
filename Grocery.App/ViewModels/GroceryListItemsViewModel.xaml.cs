
<?xml version="1.0" encoding="utf-8"?>

# GroceryListItemsViewModel.cs

```csharp
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Grocery.Core.Interfaces.Services;
using Grocery.Core.Models;

namespace Grocery.App.ViewModels
{
    [QueryProperty(nameof(GroceryList), nameof(GroceryList))]
    public partial class GroceryListItemsViewModel : BaseViewModel
    {
        private readonly IGroceryListItemsService _groceryListItemsService;
        private readonly IProductService _productService;
        private readonly IFileSaverService _fileSaverService;

        private string _searchText = string.Empty;

        public GroceryListItemsViewModel(
            IGroceryListItemsService groceryListItemsService,
            IProductService productService,
            IFileSaverService fileSaverService)
        {
            _groceryListItemsService = groceryListItemsService ?? throw new ArgumentNullException(nameof(groceryListItemsService));
            _productService = productService ?? throw new ArgumentNullException(nameof(productService));
            _fileSaverService = fileSaverService;

            MyGroceryListItems = new ObservableCollection<GroceryListItem>();
            AvailableProducts = new ObservableCollection<Product>();
        }

        [ObservableProperty]
        private GroceryList groceryList;

        partial void OnGroceryListChanged(GroceryList value)
        {
            _ = Load(value?.Id ?? 0);
        }

        [ObservableProperty]
        private string myMessage;

        [ObservableProperty]
        private bool isHighlighted;

        public ObservableCollection<GroceryListItem> MyGroceryListItems { get; }
        public ObservableCollection<Product> AvailableProducts { get; }

        private void GetAvailableProducts()
        {
            AvailableProducts.Clear();

            var products = _productService.GetAll() ?? Enumerable.Empty<Product>();
            var existingProductIds = MyGroceryListItems.Select(i => i.ProductId).ToHashSet();

            foreach (var p in products)
            {
                if (p == null) continue;
                if (p.Stock <= 0) continue;
                if (existingProductIds.Contains(p.Id)) continue;

                if (!string.IsNullOrWhiteSpace(_searchText))
                {
                    if (!((p.Name ?? string.Empty).ToLowerInvariant().Contains(_searchText))) continue;
                }

                AvailableProducts.Add(p);
            }
        }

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
```

---

# GroceryListItemsPage.xaml

```xml
<? xml version = "1.0" encoding = "utf-8" ?>
< ContentPage
    xmlns = "http://schemas.microsoft.com/dotnet/2021/maui"
    xmlns: x = "http://schemas.microsoft.com/winfx/2009/xaml"
    x: Class = "Grocery.App.Views.GroceryListItemsPage"
    x: Name = "RootPage"
    Title = "{Binding GroceryList.Name}" >

    < Grid RowDefinitions = "Auto,*,Auto" ColumnDefinitions = "*,*" >
        < Label Grid.Row = "0" Grid.Column = "0" Text = "{Binding MyMessage}" TextColor = "Red" HorizontalOptions = "Center" Margin = "30,0,0,10" />

        < Border Grid.Row = "1" Grid.Column = "0" Stroke = "#C49B33" StrokeThickness = "4" Padding = "5" Margin = "5" >
            < CollectionView ItemsSource = "{Binding MyGroceryListItems}" SelectionMode = "None" >
                < CollectionView.ItemsLayout >
                    < LinearItemsLayout Orientation = "Vertical" ItemSpacing = "10" />
                </ CollectionView.ItemsLayout >
                < CollectionView.ItemTemplate >
                    < DataTemplate >
                        < Frame Padding = "10" >
                            < Grid ColumnDefinitions = "*,Auto" >
                                < Label Text = "{Binding Product.Name}" VerticalOptions = "Center" />
                                < Button Text = "Remove"
                                        Command = "{Binding BindingContext.RemoveItemCommand, Source={x:Reference RootPage}}"
                                        CommandParameter = "{Binding .}"
                                        Grid.Column = "1" />
                            </ Grid >
                        </ Frame >
                    </ DataTemplate >
                </ CollectionView.ItemTemplate >
            </ CollectionView >
        </ Border >

        < Border Grid.Row = "1" Grid.Column = "1" Stroke = "#C49B33" StrokeThickness = "4" Padding = "5" Margin = "5" HorizontalOptions = "Center" >
            < StackLayout >
                < SearchBar x: Name = "SearchBar" Placeholder = "Zoek producten..." SearchCommand = "{Binding SearchCommand}" SearchCommandParameter = "{Binding Text, Source={x:Reference SearchBar}}" />
                < CollectionView ItemsSource = "{Binding AvailableProducts}" SelectionMode = "Single"
                                SelectionChangedCommand = "{Binding AddProductCommand}"
                                SelectionChangedCommandParameter = "{Binding Source={RelativeSource Self}, Path=SelectedItem}" >
                    < CollectionView.ItemsLayout >
                        < LinearItemsLayout Orientation = "Vertical" ItemSpacing = "10" />
                    </ CollectionView.ItemsLayout >
                    < CollectionView.ItemTemplate >
                        < DataTemplate >
                            < Frame Padding = "10" >
                                < Grid ColumnDefinitions = "*,Auto" >
                                    < Label Text = "{Binding Name}" VerticalOptions = "Center" />
                                    < Button Text = "Add"
                                            Command = "{Binding BindingContext.AddProductCommand, Source={x:Reference RootPage}}"
                                            CommandParameter = "{Binding .}"
                                            Grid.Column = "1" />
                                </ Grid >
                            </ Frame >
                        </ DataTemplate >
                    </ CollectionView.ItemTemplate >
                    < CollectionView.EmptyView >
                        < StackLayout HorizontalOptions = "Center" VerticalOptions = "Center" >
                            < Label Text = "Er zijn geen producten meer om toe te voegen" FontAttributes = "Bold" HorizontalTextAlignment = "Center" />
                        </ StackLayout >
                    </ CollectionView.EmptyView >
                </ CollectionView >
            </ StackLayout >
        </ Border >

        < Button Text = "Toggle Color" Grid.Row = "2" Grid.ColumnSpan = "2" Command = "{Binding ChangeColorCommand}" Margin = "10" />
    </ Grid >
</ ContentPage >
```

