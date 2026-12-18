using System.ComponentModel.DataAnnotations;

namespace Kazanım_Bazlı_Soru_Bankası_ve_Otomotik_Sınav.Models;

// Form modelleri (ViewModel): Sadece formdaki alanları taşır.
// Data Annotations = istemci tarafı + ilk kontrol. Asıl kurallar HesapService'te.

public class GirisModel
{
    [Required(ErrorMessage = "E-posta zorunlu.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta girin.")]
    [Display(Name = "E-posta")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Parola zorunlu.")]
    [DataType(DataType.Password)]
    [Display(Name = "Parola")]
    public string Parola { get; set; } = string.Empty;

    // Girişten sonra kullanıcının gitmek istediği sayfa
    public string? DonusAdresi { get; set; }
}

public class KayitModel
{
    [Required(ErrorMessage = "Ad soyad zorunlu.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Ad soyad 3-100 karakter olmalı.")]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    [Required(ErrorMessage = "E-posta zorunlu.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta girin.")]
    [Display(Name = "E-posta")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Parola zorunlu.")]
    [MinLength(8, ErrorMessage = "Parola en az 8 karakter olmalı.")]
    [DataType(DataType.Password)]
    [Display(Name = "Parola")]
    public string Parola { get; set; } = string.Empty;

    [Required(ErrorMessage = "Parola tekrarı zorunlu.")]
    [Compare(nameof(Parola), ErrorMessage = "Parolalar aynı değil.")]
    [DataType(DataType.Password)]
    [Display(Name = "Parola (tekrar)")]
    public string ParolaTekrar { get; set; } = string.Empty;
}
