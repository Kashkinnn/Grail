using System.ComponentModel.DataAnnotations;
using Grail.Application.Services;
using Grail.Core.Enums;

namespace Grail.Application.Models;

/// <summary>
/// Validates that a URL is either an app-relative path or an http/https URL.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
public sealed class SafeGrailUrlAttribute : ValidationAttribute
{
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is null || string.IsNullOrWhiteSpace(value.ToString()))
            return ValidationResult.Success;

        return GrailUrlValidator.IsSafeUrl(value.ToString())
            ? ValidationResult.Success
            : new ValidationResult(ErrorMessage ?? "URL must start with '/' or use http:// or https://.");
    }
}

/// <summary>
/// Form model for creating or editing a bookmark with DataAnnotations validation.
/// </summary>
public sealed class BookmarkFormModel
{
    [Required(ErrorMessage = "Title is required.")]
    [StringLength(200, MinimumLength = 2, ErrorMessage = "Title must be between 2 and 200 characters.")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "URL is required.")]
    [StringLength(500, ErrorMessage = "URL cannot exceed 500 characters.")]
    [SafeGrailUrl(ErrorMessage = "URL must be a relative path (e.g. /build/mechanics/...) or an http/https link.")]
    public string Url { get; set; } = string.Empty;

    public EntityKind EntityKind { get; set; } = EntityKind.Resource;

    [StringLength(300, ErrorMessage = "Subtitle cannot exceed 300 characters.")]
    public string Subtitle { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Notes cannot exceed 500 characters.")]
    public string Notes { get; set; } = string.Empty;

    public int? CollectionId { get; set; }
}

/// <summary>
/// Form model for creating or editing a bookmark collection.
/// </summary>
public sealed class CollectionFormModel
{
    [Required(ErrorMessage = "Collection name is required.")]
    [StringLength(80, MinimumLength = 2, ErrorMessage = "Collection name must be between 2 and 80 characters.")]
    public string Name { get; set; } = string.Empty;

    [StringLength(240, ErrorMessage = "Description cannot exceed 240 characters.")]
    public string Description { get; set; } = string.Empty;

    [StringLength(24)]
    public string ColorTag { get; set; } = "gold";
}

/// <summary>
/// Form model for creating or editing a custom code snippet.
/// </summary>
public sealed class SnippetFormModel
{
    [Required(ErrorMessage = "Snippet title is required.")]
    [StringLength(160, MinimumLength = 3, ErrorMessage = "Title must be between 3 and 160 characters.")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Category is required.")]
    [StringLength(80, ErrorMessage = "Category cannot exceed 80 characters.")]
    public string Category { get; set; } = "Gameplay Utility";

    public EngineKind Engine { get; set; } = EngineKind.Godot;

    public LanguageKind Language { get; set; } = LanguageKind.GDScript;

    [StringLength(60, ErrorMessage = "Engine version cannot exceed 60 characters.")]
    public string EngineVersion { get; set; } = "Godot 4.3+";

    [Required(ErrorMessage = "File name is required.")]
    [StringLength(120, ErrorMessage = "File name cannot exceed 120 characters.")]
    public string FileName { get; set; } = "custom_helper.gd";

    [Required(ErrorMessage = "Description is required.")]
    [StringLength(400, MinimumLength = 5, ErrorMessage = "Description must be between 5 and 400 characters.")]
    public string Description { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Setup notes cannot exceed 500 characters.")]
    public string SetupNotes { get; set; } = string.Empty;

    [Required(ErrorMessage = "Code content is required.")]
    [StringLength(20000, MinimumLength = 5, ErrorMessage = "Code must be at least 5 characters.")]
    public string CodeRaw { get; set; } = string.Empty;

    [StringLength(200, ErrorMessage = "Tags cannot exceed 200 characters.")]
    public string TagsCsv { get; set; } = "custom";
}

/// <summary>
/// Form model for Supabase email/password sign-in and registration.
/// </summary>
public sealed class AuthFormModel
{
    [Required(ErrorMessage = "Email address is required.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    [StringLength(200)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required.")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Password must be at least 6 characters.")]
    public string Password { get; set; } = string.Empty;
}
