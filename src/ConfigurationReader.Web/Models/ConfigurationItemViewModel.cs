using System;
using System.ComponentModel.DataAnnotations;

namespace ConfigurationReader.Web.Models
{
    public class ConfigurationItemViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Uygulama Adı gereklidir")]
        [StringLength(100, ErrorMessage = "Uygulama Adı 100 karakteri geçemez")]
        [Display(Name = "Uygulama Adı")]
        public string ApplicationName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Ad gereklidir")]
        [StringLength(200, ErrorMessage = "Ad 200 karakteri geçemez")]
        [Display(Name = "Ad")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Değer gereklidir")]
        [Display(Name = "Değer")]
        public string Value { get; set; } = string.Empty;

        [Required(ErrorMessage = "Tip gereklidir")]
        [Display(Name = "Tip")]
        public string Type { get; set; } = "string";

        [Display(Name = "Aktif")]
        public bool IsActive { get; set; } = true;

        [Display(Name = "Oluşturulma Tarihi")]
        public DateTime CreatedAt { get; set; }

        [Display(Name = "Güncellenme Tarihi")]
        public DateTime UpdatedAt { get; set; }
    }
}

