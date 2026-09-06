using Microsoft.AspNetCore.Http;
using System;
using System.ComponentModel.DataAnnotations;

namespace SchoolManagement.Models;

public class AdmissionApplicationModel
{
    [Required] public string FullName { get; set; } = string.Empty;
    [Required] public DateTime DateOfBirth { get; set; }
    [Required] public string Gender { get; set; } = string.Empty;
    public string? BloodGroup { get; set; }
    
    [Required] public string FatherName { get; set; } = string.Empty;
    [Required] public string MotherName { get; set; } = string.Empty;
    [Required, Phone] public string GuardianPhone { get; set; } = string.Empty;
    [EmailAddress] public string? Email { get; set; }
    public string? RelationshipWithStudent { get; set; }
    
    [Required] public string Address { get; set; } = string.Empty;
    [Required] public string City { get; set; } = string.Empty;
    [Required] public string State { get; set; } = string.Empty;
    [Required] public string PinCode { get; set; } = string.Empty;
    
    public string? LastSchool { get; set; }
    public string? LastClassCompleted { get; set; }
    [Range(0, 100, ErrorMessage = "Percentage must be between 0 and 100.")]
    public decimal? Percentage { get; set; }
    public int? PassingYear { get; set; }
    
    [Required] public string Class { get; set; } = string.Empty;
    [Required] public string AcademicSession { get; set; } = string.Empty;

    public string? EnglishUnderstanding { get; set; }
    
    public IFormFile? BirthCertificate { get; set; }
    public IFormFile? AadhaarCard { get; set; }
    public IFormFile? PreviousMarksheet { get; set; }
    public IFormFile? TransferCertificate { get; set; }
}

public class AdmissionApplication
{
    public int Id { get; set; }
    public string ApplicationNumber { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string Phone { get; set; } = string.Empty;
    public DateTime DateOfBirth { get; set; }
    public string Gender { get; set; } = string.Empty;
    public string? BloodGroup { get; set; }
    public string FatherName { get; set; } = string.Empty;
    public string MotherName { get; set; } = string.Empty;
    public string? RelationshipWithStudent { get; set; }
    public string Address { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string PinCode { get; set; } = string.Empty;
    public string? LastSchool { get; set; }
    public string? LastClassCompleted { get; set; }
    public decimal? Percentage { get; set; }
    public int? PassingYear { get; set; }
    public string ClassName { get; set; } = string.Empty;
    public string AcademicSession { get; set; } = string.Empty;
    public string? EnglishUnderstanding { get; set; }
    public string? BirthCertificatePath { get; set; }
    public string? AadhaarPath { get; set; }
    public string? MarksheetPath { get; set; }
    public string? TransferCertPath { get; set; }
    public string Status { get; set; } = "Submitted";
    public string ExamEligibilityStatus { get; set; } = "Eligible";
    public int? UserId { get; set; }
    public int? StudentId { get; set; }
    public string? AdmissionNumber { get; set; }
    public DateTime CreatedAt { get; set; }
}
