using System;
using System.ComponentModel.DataAnnotations;

namespace FakeCoursera.Models.ViewModels
{
    public class CertificateListItemViewModel
    {
        public int Id { get; set; }
        public string CertificateUrl { get; set; } = string.Empty;
        public DateTime IssuedDate { get; set; }
        public string CourseTitle { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
    }

    public class CertificateEditViewModel
    {
        [Required]
        public int Id { get; set; }

        [Required]
        [Url]
        [Display(Name = "Certificate URL")]
        public string CertificateUrl { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Issued date")]
        public DateTime IssuedDate { get; set; }

        public string CourseTitle { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
    }
}
