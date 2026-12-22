using Microsoft.AspNetCore.Authorization;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace swas.DAL.Models
{
    [AllowAnonymous]
    public class UnitDtl
    {
        [Key]
        [Column("unitid")]
        public int unitid { get; set; }

        [Required]
        [Column("unitname", TypeName = "varchar(200)")]
        [Display(Name = "Unit Name")]
        [StringLength(200)]
        public string UnitName { get; set; } = string.Empty;

        [Required]
        [Column("comdid")]
        [Display(Name = "Command")]
        public int Command { get; set; }

        [Required]
        [Column("unitSusNo", TypeName = "varchar(200)")]
        [Display(Name = "SUS No")]
        [StringLength(200)]
        public string UnitSusNo { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Type (Unit/Fmn)")]
        public int TypeId { get; set; }

        [Required]
        [Display(Name = "Corps")]
        public int CorpsId { get; set; }

        [Required]
        [Column("status")]
        public bool Status { get; set; }

        [Column("commentreqdid")]
        public bool? commentreqdid { get; set; }

        [Column("updatedby", TypeName = "varchar(200)")]
        [Display(Name = "Updated By")]
        public string? UpdatedBy { get; set; }

        [Required]
        [DataType(DataType.Date)]
        [DisplayFormat(
            DataFormatString = "{0:dd-MM-yyyy}",
            ApplyFormatInEditMode = true)]
        [Column("updateddt", TypeName = "datetime2(7)")]
        [Display(Name = "Updated Dt")]
        public DateTime UpdatedDate { get; set; }

        [NotMapped]
        public string? ComdAbbreviation { get; set; }

        [NotMapped]
        public string? Corps { get; set; }

        [NotMapped]
        public string? Types { get; set; }

        [NotMapped]
        public string? EnctyptID { get; set; }

        [NotMapped]
        public int? Updatecde { get; set; }

        [NotMapped]
        public string? Remarks { get; set; }

        [NotMapped]
        public int? InitialStatus { get; set; }
    }
}