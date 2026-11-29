using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace Application.DTOs {
    public class AssetReadDTO {
        public Guid Id { get; set; }
        public string Faction { get; set; }
        public string Name { get; set; }
        public sbyte DpCost { get; set; }
        public string Description { get; set; } = string.Empty;
        public sbyte Status { get; set; }
    }
    public class AssetCreateDTO {
        public string Faction { get; set; }
        public string Name { get; set; }
        public sbyte DpCost { get; set; }
        public string Description { get; set; } = string.Empty;
        [Range(0, 1)]
        public sbyte Status { get; set; } = 0;
    }

    public class AssetUpdateDTO : AssetCreateDTO {

    }
}
