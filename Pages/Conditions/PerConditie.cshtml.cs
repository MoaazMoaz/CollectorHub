using CollectorHub.Data;
using CollectorHub.Models;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Verzamelaars_App.Models;

namespace CollectorHub.Pages.Items
{
    public class PerConditieModel : PageModel
    {
        private readonly ConditionRepository _condRepo;
        private readonly ItemRepository _itemRepo;

        public PerConditieModel(ConditionRepository condRepo, ItemRepository itemRepo)
        {
            _condRepo = condRepo;
            _itemRepo = itemRepo;
        }

        public List<Condition> Conditions { get; set; } = new();
        public List<Item> Items { get; set; } = new();
        public Condition? GeselecteerdeConditie { get; set; }
        public int? GeselecteerdeConditieId { get; set; }
        public Dictionary<int, int> AantalPerConditie { get; set; } = new();

        public void OnGet(int? conditieId)
        {
            Conditions = _condRepo.GetAll();

            AantalPerConditie = _itemRepo.GetAll()
                .Where(i => i.ConditionId.HasValue)
                .GroupBy(i => i.ConditionId!.Value)
                .ToDictionary(g => g.Key, g => g.Count());
                
            if (conditieId.HasValue)
            {
                GeselecteerdeConditieId = conditieId;
                GeselecteerdeConditie = _condRepo.GetById(conditieId.Value);
                Items = _itemRepo.GetByConditie(conditieId.Value);
            }
        }
    }
}