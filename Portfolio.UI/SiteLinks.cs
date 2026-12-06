namespace Portfolio.UI;

/// <summary>Links used in more than one place, so they can't drift apart.</summary>
public static class SiteLinks
{
    /// <summary>The resume PDF, served from wwwroot/docs. The footer and the resume page's Download button both use it.</summary>
    public const string ResumePdf = "docs/Mark_Hollingsworth_Resume.pdf";

    /// <summary>The file name the resume is saved as when downloaded.</summary>
    public const string ResumeFileName = "Mark_Hollingsworth_Resume.pdf";

    /// <summary>The XML sitemap for search engines, linked from the footer and the page head.</summary>
    public const string Sitemap = Seo.Sitemap.SitemapPath;
}
