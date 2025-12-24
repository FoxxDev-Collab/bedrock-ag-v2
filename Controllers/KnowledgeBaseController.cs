using Compliance_Tracker.Data;
using Compliance_Tracker.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Compliance_Tracker.Controllers
{
    [Authorize]
    public class KnowledgeBaseController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public KnowledgeBaseController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: KnowledgeBase
        public async Task<IActionResult> Index(int? teamId, int? categoryId, string? status, string? searchQuery)
        {
            var currentUser = await _userManager.GetUserAsync(User);

            // Get teams the current user is a member of
            var userTeamIds = await _context.UserTeamMemberships
                .Where(utm => utm.UserId == currentUser.Id && utm.IsActive)
                .Select(utm => utm.TeamId)
                .ToListAsync();

            var articlesQuery = _context.KnowledgeArticles
                .Include(a => a.Author)
                .Include(a => a.Category)
                .Include(a => a.Team)
                .Where(a => !a.IsDeleted && userTeamIds.Contains(a.TeamId));

            // Apply filters
            if (teamId.HasValue)
            {
                articlesQuery = articlesQuery.Where(a => a.TeamId == teamId.Value);
            }

            if (categoryId.HasValue)
            {
                articlesQuery = articlesQuery.Where(a => a.CategoryId == categoryId.Value);
            }

            if (!string.IsNullOrEmpty(status))
            {
                articlesQuery = articlesQuery.Where(a => a.Status == status);
            }

            if (!string.IsNullOrEmpty(searchQuery))
            {
                articlesQuery = articlesQuery.Where(a =>
                    a.Title.Contains(searchQuery) ||
                    a.Content.Contains(searchQuery) ||
                    (a.Tags != null && a.Tags.Contains(searchQuery)));
            }

            var articles = await articlesQuery
                .OrderByDescending(a => a.IsPinned)
                .ThenByDescending(a => a.ModifiedDate ?? a.CreatedDate)
                .ToListAsync();

            // Get teams and categories for filters
            ViewBag.Teams = await _context.Teams
                .Where(t => t.IsActive && userTeamIds.Contains(t.Id))
                .OrderBy(t => t.Name)
                .ToListAsync();

            ViewBag.Categories = await _context.KnowledgeCategories
                .Where(c => c.IsActive && userTeamIds.Contains(c.TeamId))
                .OrderBy(c => c.Name)
                .ToListAsync();

            ViewBag.CurrentTeamId = teamId;
            ViewBag.CurrentCategoryId = categoryId;
            ViewBag.CurrentStatus = status;
            ViewBag.CurrentSearchQuery = searchQuery;

            return View(articles);
        }

        // GET: KnowledgeBase/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var currentUser = await _userManager.GetUserAsync(User);

            var article = await _context.KnowledgeArticles
                .Include(a => a.Author)
                .Include(a => a.Category)
                .Include(a => a.Team)
                .Include(a => a.Comments.Where(c => !c.IsDeleted))
                    .ThenInclude(c => c.User)
                .Include(a => a.Links)
                .Include(a => a.Versions.Where(v => v.IsCurrentVersion))
                .FirstOrDefaultAsync(m => m.Id == id && !m.IsDeleted);

            if (article == null)
            {
                return NotFound();
            }

            // Check if user has access to this article (via team membership)
            var hasAccess = await _context.UserTeamMemberships
                .AnyAsync(utm => utm.UserId == currentUser.Id && utm.TeamId == article.TeamId && utm.IsActive);

            if (!hasAccess)
            {
                return Forbid();
            }

            // Increment view count
            article.ViewCount++;
            await _context.SaveChangesAsync();

            return View(article);
        }

        // GET: KnowledgeBase/Create
        public async Task<IActionResult> Create(int? teamId, int? templateId)
        {
            var currentUser = await _userManager.GetUserAsync(User);

            // Get teams the current user is a member of
            var userTeams = await _context.UserTeamMemberships
                .Where(utm => utm.UserId == currentUser.Id && utm.IsActive)
                .Include(utm => utm.Team)
                .Select(utm => utm.Team)
                .Where(t => t.IsActive)
                .OrderBy(t => t.Name)
                .ToListAsync();

            if (!userTeams.Any())
            {
                TempData["ErrorMessage"] = "You must be a member of at least one team to create articles.";
                return RedirectToAction(nameof(Index));
            }

            ViewBag.Teams = userTeams;

            // Get categories for the selected team or first team
            var selectedTeamId = teamId ?? userTeams.First().Id;
            ViewBag.Categories = await _context.KnowledgeCategories
                .Where(c => c.IsActive && c.TeamId == selectedTeamId)
                .OrderBy(c => c.DisplayOrder)
                .ThenBy(c => c.Name)
                .ToListAsync();

            // Get templates
            ViewBag.Templates = await _context.ArticleTemplates
                .Where(t => t.IsActive && (t.TeamId == null || t.TeamId == selectedTeamId))
                .OrderBy(t => t.Name)
                .ToListAsync();

            var article = new KnowledgeArticle
            {
                TeamId = selectedTeamId,
                Status = "Draft"
            };

            // Load template if specified
            if (templateId.HasValue)
            {
                var template = await _context.ArticleTemplates.FindAsync(templateId.Value);
                if (template != null)
                {
                    article.Content = template.Content;
                    article.CategoryId = template.CategoryId;
                }
            }

            return View(article);
        }

        // POST: KnowledgeBase/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Title,Content,Summary,Status,CategoryId,TeamId,Tags")] KnowledgeArticle article)
        {
            // Remove validation errors for fields we'll set programmatically
            ModelState.Remove("CreatedBy");
            ModelState.Remove("AuthorId");
            ModelState.Remove("Author");
            ModelState.Remove("Team");
            ModelState.Remove("Category");

            if (ModelState.IsValid)
            {
                var currentUser = await _userManager.GetUserAsync(User);

                // Verify user is a member of the specified team
                var isMember = await _context.UserTeamMemberships
                    .AnyAsync(utm => utm.UserId == currentUser.Id && utm.TeamId == article.TeamId && utm.IsActive);

                if (!isMember)
                {
                    TempData["ErrorMessage"] = "You must be a member of the selected team to create articles for it.";
                    return RedirectToAction(nameof(Index));
                }

                article.AuthorId = currentUser.Id;
                article.CreatedBy = currentUser.UserName ?? "System";
                article.CreatedDate = DateTime.UtcNow;
                article.CurrentVersionNumber = 1;
                article.ViewCount = 0;
                article.IsDeleted = false;

                _context.Add(article);
                await _context.SaveChangesAsync();

                // Create initial version
                var version = new ArticleVersion
                {
                    ArticleId = article.Id,
                    VersionNumber = 1,
                    Title = article.Title,
                    Content = article.Content,
                    Summary = article.Summary,
                    ChangeNotes = "Initial version",
                    CreatedBy = currentUser.Id,
                    CreatedDate = DateTime.UtcNow,
                    IsCurrentVersion = true
                };
                _context.ArticleVersions.Add(version);
                await _context.SaveChangesAsync();

                TempData["ToastMessage"] = $"Article '{article.Title}' created successfully!";
                TempData["ToastVariant"] = "success";

                return RedirectToAction(nameof(Details), new { id = article.Id });
            }

            // Reload dropdowns if validation fails
            var user = await _userManager.GetUserAsync(User);
            var userTeams = await _context.UserTeamMemberships
                .Where(utm => utm.UserId == user.Id && utm.IsActive)
                .Include(utm => utm.Team)
                .Select(utm => utm.Team)
                .Where(t => t.IsActive)
                .OrderBy(t => t.Name)
                .ToListAsync();

            ViewBag.Teams = userTeams;
            ViewBag.Categories = await _context.KnowledgeCategories
                .Where(c => c.IsActive && c.TeamId == article.TeamId)
                .OrderBy(c => c.DisplayOrder)
                .ThenBy(c => c.Name)
                .ToListAsync();

            return View(article);
        }

        // GET: KnowledgeBase/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var currentUser = await _userManager.GetUserAsync(User);

            var article = await _context.KnowledgeArticles
                .Include(a => a.Team)
                .FirstOrDefaultAsync(a => a.Id == id && !a.IsDeleted);

            if (article == null)
            {
                return NotFound();
            }

            // Check if user has access to edit (must be team member)
            var isMember = await _context.UserTeamMemberships
                .AnyAsync(utm => utm.UserId == currentUser.Id && utm.TeamId == article.TeamId && utm.IsActive);

            if (!isMember)
            {
                return Forbid();
            }

            ViewBag.Categories = await _context.KnowledgeCategories
                .Where(c => c.IsActive && c.TeamId == article.TeamId)
                .OrderBy(c => c.DisplayOrder)
                .ThenBy(c => c.Name)
                .ToListAsync();

            return View(article);
        }

        // POST: KnowledgeBase/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Title,Content,Summary,Status,CategoryId,TeamId,Tags,CurrentVersionNumber")] KnowledgeArticle article, string? changeNotes)
        {
            if (id != article.Id)
            {
                return NotFound();
            }

            // Remove validation errors for fields we'll set programmatically
            ModelState.Remove("ModifiedBy");
            ModelState.Remove("CreatedBy");
            ModelState.Remove("AuthorId");
            ModelState.Remove("Author");
            ModelState.Remove("Team");
            ModelState.Remove("Category");

            if (ModelState.IsValid)
            {
                try
                {
                    var currentUser = await _userManager.GetUserAsync(User);

                    // Verify user is a member of the team
                    var isMember = await _context.UserTeamMemberships
                        .AnyAsync(utm => utm.UserId == currentUser.Id && utm.TeamId == article.TeamId && utm.IsActive);

                    if (!isMember)
                    {
                        return Forbid();
                    }

                    // Get the existing article
                    var existingArticle = await _context.KnowledgeArticles.FindAsync(id);
                    if (existingArticle == null)
                    {
                        return NotFound();
                    }

                    // Mark previous version as not current
                    var previousVersion = await _context.ArticleVersions
                        .FirstOrDefaultAsync(v => v.ArticleId == id && v.IsCurrentVersion);
                    if (previousVersion != null)
                    {
                        previousVersion.IsCurrentVersion = false;
                    }

                    // Update article
                    existingArticle.Title = article.Title;
                    existingArticle.Content = article.Content;
                    existingArticle.Summary = article.Summary;
                    existingArticle.Status = article.Status;
                    existingArticle.CategoryId = article.CategoryId;
                    existingArticle.Tags = article.Tags;
                    existingArticle.ModifiedBy = currentUser.UserName ?? "System";
                    existingArticle.ModifiedDate = DateTime.UtcNow;
                    existingArticle.CurrentVersionNumber++;

                    // Create new version
                    var newVersion = new ArticleVersion
                    {
                        ArticleId = existingArticle.Id,
                        VersionNumber = existingArticle.CurrentVersionNumber,
                        Title = article.Title,
                        Content = article.Content,
                        Summary = article.Summary,
                        ChangeNotes = changeNotes ?? "Updated article",
                        CreatedBy = currentUser.Id,
                        CreatedDate = DateTime.UtcNow,
                        IsCurrentVersion = true
                    };
                    _context.ArticleVersions.Add(newVersion);

                    await _context.SaveChangesAsync();

                    TempData["ToastMessage"] = $"Article '{article.Title}' updated successfully!";
                    TempData["ToastVariant"] = "success";

                    return RedirectToAction(nameof(Details), new { id = article.Id });
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ArticleExists(article.Id))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
            }

            ViewBag.Categories = await _context.KnowledgeCategories
                .Where(c => c.IsActive && c.TeamId == article.TeamId)
                .OrderBy(c => c.DisplayOrder)
                .ThenBy(c => c.Name)
                .ToListAsync();

            return View(article);
        }

        // POST: KnowledgeBase/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var currentUser = await _userManager.GetUserAsync(User);

            var article = await _context.KnowledgeArticles
                .Include(a => a.Team)
                .FirstOrDefaultAsync(a => a.Id == id && !a.IsDeleted);

            if (article == null)
            {
                return NotFound();
            }

            // Check if user has access (must be team member)
            var isMember = await _context.UserTeamMemberships
                .AnyAsync(utm => utm.UserId == currentUser.Id && utm.TeamId == article.TeamId && utm.IsActive);

            if (!isMember)
            {
                return Forbid();
            }

            // Soft delete
            article.IsDeleted = true;
            article.DeletedBy = currentUser.UserName ?? "System";
            article.DeletedDate = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            TempData["ToastMessage"] = $"Article '{article.Title}' deleted successfully!";
            TempData["ToastVariant"] = "success";

            return RedirectToAction(nameof(Index));
        }

        // GET: KnowledgeBase/Versions/5
        public async Task<IActionResult> Versions(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var currentUser = await _userManager.GetUserAsync(User);

            var article = await _context.KnowledgeArticles
                .Include(a => a.Team)
                .Include(a => a.Versions)
                    .ThenInclude(v => v.CreatedByUser)
                .FirstOrDefaultAsync(a => a.Id == id && !a.IsDeleted);

            if (article == null)
            {
                return NotFound();
            }

            // Check if user has access
            var hasAccess = await _context.UserTeamMemberships
                .AnyAsync(utm => utm.UserId == currentUser.Id && utm.TeamId == article.TeamId && utm.IsActive);

            if (!hasAccess)
            {
                return Forbid();
            }

            var versions = article.Versions.OrderByDescending(v => v.VersionNumber).ToList();

            ViewBag.Article = article;

            return View(versions);
        }

        // POST: KnowledgeBase/Restore
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Restore(int articleId, int versionNumber)
        {
            var currentUser = await _userManager.GetUserAsync(User);

            var article = await _context.KnowledgeArticles
                .Include(a => a.Team)
                .FirstOrDefaultAsync(a => a.Id == articleId && !a.IsDeleted);

            if (article == null)
            {
                return NotFound();
            }

            // Check if user has access
            var isMember = await _context.UserTeamMemberships
                .AnyAsync(utm => utm.UserId == currentUser.Id && utm.TeamId == article.TeamId && utm.IsActive);

            if (!isMember)
            {
                return Forbid();
            }

            var versionToRestore = await _context.ArticleVersions
                .FirstOrDefaultAsync(v => v.ArticleId == articleId && v.VersionNumber == versionNumber);

            if (versionToRestore == null)
            {
                return NotFound();
            }

            // Mark current version as not current
            var currentVersion = await _context.ArticleVersions
                .FirstOrDefaultAsync(v => v.ArticleId == articleId && v.IsCurrentVersion);
            if (currentVersion != null)
            {
                currentVersion.IsCurrentVersion = false;
            }

            // Update article with restored content
            article.Title = versionToRestore.Title;
            article.Content = versionToRestore.Content;
            article.Summary = versionToRestore.Summary;
            article.ModifiedBy = currentUser.UserName ?? "System";
            article.ModifiedDate = DateTime.UtcNow;
            article.CurrentVersionNumber++;

            // Create new version from restored content
            var newVersion = new ArticleVersion
            {
                ArticleId = article.Id,
                VersionNumber = article.CurrentVersionNumber,
                Title = versionToRestore.Title,
                Content = versionToRestore.Content,
                Summary = versionToRestore.Summary,
                ChangeNotes = $"Restored from version {versionNumber}",
                CreatedBy = currentUser.Id,
                CreatedDate = DateTime.UtcNow,
                IsCurrentVersion = true
            };
            _context.ArticleVersions.Add(newVersion);

            await _context.SaveChangesAsync();

            TempData["ToastMessage"] = $"Article restored to version {versionNumber} successfully!";
            TempData["ToastVariant"] = "success";

            return RedirectToAction(nameof(Details), new { id = articleId });
        }

        // POST: KnowledgeBase/AddComment
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddComment(int id, string content)
        {
            if (string.IsNullOrWhiteSpace(content))
            {
                TempData["ErrorMessage"] = "Comment content cannot be empty.";
                return RedirectToAction(nameof(Details), new { id });
            }

            var currentUser = await _userManager.GetUserAsync(User);

            var article = await _context.KnowledgeArticles
                .Include(a => a.Team)
                .FirstOrDefaultAsync(a => a.Id == id && !a.IsDeleted);

            if (article == null)
            {
                return NotFound();
            }

            // Check if user has access
            var hasAccess = await _context.UserTeamMemberships
                .AnyAsync(utm => utm.UserId == currentUser.Id && utm.TeamId == article.TeamId && utm.IsActive);

            if (!hasAccess)
            {
                return Forbid();
            }

            var comment = new ArticleComment
            {
                ArticleId = id,
                Content = content,
                UserId = currentUser.Id,
                CreatedDate = DateTime.UtcNow,
                IsDeleted = false
            };

            _context.ArticleComments.Add(comment);
            await _context.SaveChangesAsync();

            TempData["ToastMessage"] = "Comment added successfully!";
            TempData["ToastVariant"] = "success";

            return RedirectToAction(nameof(Details), new { id });
        }

        private bool ArticleExists(int id)
        {
            return _context.KnowledgeArticles.Any(e => e.Id == id && !e.IsDeleted);
        }
    }
}
