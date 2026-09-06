using Microsoft.AspNetCore.Mvc;
using SchoolManagement.Models;

namespace SchoolManagement.Controllers;

public class SchoolActivitiesController : Controller
{
    [HttpGet("Activities")]
    [HttpGet("SchoolActivities")]
    public IActionResult Index()
    {
        var allActivities = SchoolActivityData.GetAllActivities();
        return View(allActivities);
    }

    [HttpGet("Sports")]
    public IActionResult Sports() => RenderActivity("sports");

    [HttpGet("Music")]
    public IActionResult Music() => RenderActivity("music");

    [HttpGet("Arts")]
    public IActionResult Arts() => RenderActivity("arts");

    [HttpGet("Competitions")]
    public IActionResult Competitions() => RenderActivity("competitions");

    [HttpGet("BulletinBoard")]
    public IActionResult BulletinBoard() => RenderActivity("bulletinboard");

    [HttpGet("Rangoli")]
    public IActionResult Rangoli() => RenderActivity("rangoli");

    [HttpGet("ScienceLab")]
    public IActionResult ScienceLab() => RenderActivity("sciencelab");

    [HttpGet("BiologyLab")]
    public IActionResult BiologyLab() => RenderActivity("biologylab");

    [HttpGet("Activities/{slug}")]
    public IActionResult Detail(string slug) => RenderActivity(slug);

    private IActionResult RenderActivity(string slug)
    {
        var activity = SchoolActivityData.GetActivity(slug);
        if (activity == null)
        {
            return NotFound();
        }
        return View("Detail", activity);
    }
}
