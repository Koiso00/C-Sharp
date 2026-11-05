using ComputerStore.Core.Entities;
using ComputerStore.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ComputerStore.WebApp.Pages.Inventory
{
    public class IndexModel : PageModel
    {
        private readonly InventoryService _inventoryService;

        public IndexModel(InventoryService inventoryService)
        {
            _inventoryService = inventoryService;
        }

        public List<SanPham> InventoryItems { get; set; } = new();

        [BindProperty(SupportsGet = true)]
        public string? Keyword { get; set; }

        [BindProperty(SupportsGet = true)]
        public bool WarningOnly { get; set; }

        public async Task OnGetAsync()
        {
            InventoryItems = await _inventoryService.GetInventoryListAsync(Keyword, WarningOnly);
        }
    }
}
