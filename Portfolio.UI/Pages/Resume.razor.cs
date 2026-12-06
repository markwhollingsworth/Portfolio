using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Portfolio.UI.Pages
{
    public partial class Resume : ComponentBase
    {
        [Inject]
        public IJSRuntime JSRuntime { get; set; } = default!;

        private bool _pluginsInitialized = false;
        private string? _resumeUrl;
        private bool _isDownloading = false;

        protected override void OnInitialized()
        {
            _resumeUrl = Configuration.GetValue<string>("ResumeUrl");
        }

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (firstRender && !_pluginsInitialized)
            {
                await Task.Delay(150);
                await JSRuntime.InvokeVoidAsync("interop.initializeResumePagePlugins");
                _pluginsInitialized = true;
            }
        }

        /// <summary>The footer column the resume's "Contact Information" link scrolls to.</summary>
        public const string ContactSectionId = "footerContact";

        private async Task ScrollToContact() =>
            await JSRuntime.InvokeVoidAsync("interop.scrollToId", ContactSectionId);

        private async Task DownloadResume()
        {
            if (string.IsNullOrEmpty(_resumeUrl)) return;

            try
            {
                _isDownloading = true;
                StateHasChanged();

                await JSRuntime.InvokeVoidAsync("downloadFile", _resumeUrl, "Mark_Hollingsworth_Resume.pdf");
            }
            finally
            {
                _isDownloading = false;
                StateHasChanged();
            }
        }

        private sealed record Job(
            string Title,
            string Company,
            string? CompanyUrl,
            string Location,
            DateTime Start,
            DateTime? End,
            string[] Highlights,
            string Technologies = "");

        private sealed record SkillGroup(string Name, string[] Skills);

        private static readonly Job[] Jobs =
        [
            new("Senior Software Developer", "Brinks Home Security", "https://www.brinkshome.com/", "Dallas, TX",
                new DateTime(2023, 7, 1), null,
                [
                    "Led development of a device-syncing platform integrating third-party systems with Brinks, ensuring accurate, real-time customer device data used for emergency dispatch and event handling",
                    "Directed a cross-functional team of 5 developers and 4 QA engineers through the full SDLC during a major ERP migration from NetSuite to Business Central, delivering on schedule and reducing operational disruption",
                    "Collaborated with operations, sales, support, and offshore teams to deliver production fixes, perform root-cause analysis, and drive cross-team initiatives that improved system stability and communication flow",
                    "Built automated job suites for data cleanup, job-scheduling synchronization, and employee onboarding, reducing manual workload and improving operational consistency",
                    "Served as Scrum Master by leading standups, refining stories with product owners, and managing sprint execution to maintain predictable delivery and team alignment",
                    "Managed operational security tasks, including API-key rotations, client-secret rotations, and technician-access controls, to strengthen system security and maintain compliance",
                ],
                "C#/.NET 8, SQL Server, Azure, Vue.js, HTML, JavaScript, CSS"),

            new("Senior Software Developer", "Salt River Project (SRP)", "https://www.srpnet.com/", "Tempe, AZ",
                new DateTime(2022, 3, 1), new DateTime(2023, 7, 1),
                [
                    "Replaced vulnerable third-party integrations with secure, approved solutions, ensuring uninterrupted water-bill printing and queue processing while reducing security risk",
                    "Enhanced customer-facing water-services applications with credits, bill viewing, notifications, and other high-value features that improved user experience and reduced support requests",
                    "Refactored a legacy desktop application to use centralized APIs instead of direct SQL, improving maintainability and enabling consistent data-access patterns across teams",
                    "Transitioned 148 API endpoints from Entity Framework to Dapper, validating accuracy through SIT, UAT, and side-by-side comparisons to ensure performance gains without regressions",
                    "Served as a documentation consultant by producing monthly reports and training teams on best practices, improving documentation quality and onboarding efficiency",
                    "Participated in the on-call rotation, resolving production issues within SLA targets and maintaining system reliability during critical incidents",
                ],
                "Angular, C#/.NET, SQL Server, Azure, HTML, JavaScript, CSS"),

            new("Senior Software Developer", "Hypur", "https://hypur.com/", "Scottsdale, AZ",
                new DateTime(2018, 9, 1), new DateTime(2022, 1, 1),
                [
                    "Implemented native iOS enhancements enabling customers to securely link bank accounts via Plaid, reducing onboarding friction and improving mobile checkout readiness",
                    "Refactored high-traffic stored procedures to eliminate performance bottlenecks, improving query efficiency and stabilizing peak-time operations",
                    "Investigated production issues and partnered with QA and leadership to deliver timely fixes, reducing incident duration and improving system reliability",
                    "Performed code reviews in Azure DevOps to elevate code quality, ensure standards compliance, and mentor developers through actionable feedback",
                    "Rebuilt invoice-import workflows and added bidirectional invoice data exchange, increasing data accuracy and reducing manual reconciliation",
                    "Supported external developers integrating with internal microservices, accelerating partner onboarding and reducing integration defects",
                    "Designed a pandemic-era safe-checkout system enabling text-based order completion, maintaining business continuity while reducing in-person contact",
                    "Built nightly METRC data-pull jobs and reporting dashboards, improving regulatory compliance and providing leadership with timely operational insights",
                    "Led internal developer training and authored technical documentation to standardize practices and accelerate team ramp-up",
                    "Published internal NuGet packages and automated deployment scripts, streamlining development workflows and reducing release effort",
                    "Created SQL cleanup scripts to manage post-release test data, ensuring clean environments and reducing QA cycle delays",
                    "Automated handling of R16 ACH codes to disable consumer accounts, improving compliance and reducing manual intervention",
                    "Enhanced reporting tools with CSV and Excel export capabilities, enabling faster data analysis and reducing ad-hoc reporting requests",
                ]),

            new("Software Developer", "Genius Avenue", null, "Scottsdale, AZ",
                new DateTime(2017, 3, 1), new DateTime(2018, 9, 1),
                [
                    "Integrated new consumers, orders, and transactions into a legacy platform using Azure Functions, improving data flow reliability and reducing manual onboarding effort",
                    "Delivered enhancements supporting multiple health-insurance group types, increasing system accuracy and reducing processing errors for group-specific rules",
                    "Built APIs to revoke member benefit approvals, enabling faster administrative actions and improving compliance with benefit-management policies",
                    "Produced and maintained financial and operational reports that improved visibility for leadership and supported timely decision-making",
                ]),

            new("Software Developer", "U-Haul", "https://www.uhaul.com/", "Phoenix, AZ",
                new DateTime(2012, 5, 1), new DateTime(2017, 3, 1),
                [
                    "Modernized legacy systems by rewriting core corporate account and hitch-sales features from Web Forms to ASP.NET MVC 4, reducing maintenance effort and improving feature delivery speed",
                    "Enhanced platform search visibility by extending a Windows service to index blog content, increasing content discoverability for end users",
                    "Delivered a suite of internal tools (reporting dashboards, corporate account management utilities, and repair-shop/vehicle-repair tracking features) that improved administrative efficiency and reduced manual workflows",
                    "Implemented accurate reservation cost-calculation logic that improved pricing transparency and reduced support inquiries",
                ]),
        ];

        private static readonly SkillGroup[] SkillGroups =
        [
            new("Languages & Frameworks", ["C#", ".NET", "ASP.NET MVC", "Vue.js", "Web Forms", "SQL", "Native iOS Development"]),
            new("Full Stack Development", ["Server-side Application Development", "Customer-Facing Web Applications", "API-driven User Experiences", "Legacy Application Modernization"]),
            new("APIs & Integration", ["REST APIs", "Microservices", "Third-Party Integrations", "Plaid", "ERP Integration", "Scheduling Integrations"]),
            new("Data & Persistence", ["SQL Server", "Entity Framework", "Dapper", "Stored Procedures", "Data Cleanup", "Reporting", "CSV and Excel Exports"]),
            new("Cloud & Automation", ["Azure Functions", "Automated Jobs", "Deployment Scripts", "NuGet Packages", "Scheduled Data Synchronization"]),
            new("DevOps & Delivery", ["Azure DevOps", "Code Reviews", "CI/CD Practices", "SIT", "UAT", "Production Support", "Root-Cause Analysis", "On-Call Operations"]),
            new("Architecture & Security", ["API-centric Architecture", "Secure Integrations", "API-key and Client-secret Rotation", "Access Controls", "Performance Optimization"]),
            new("Leadership", ["Agile/Scrum", "Scrum Master Responsibilities", "Sprint Planning", "Story Refinement", "Cross-functional Leadership", "Mentoring", "Technical Documentation"]),
        ];

        private string CalculateDuration(DateTime startDate, DateTime? endDate = null)
        {
            var end = endDate ?? new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
            var start = startDate;

            if (end < start)
            {
                return "(0 months)";
            }

            int years = end.Year - start.Year;
            int months = end.Month - start.Month;

            // Adjust if months is negative
            if (months < 0)
            {
                years--;
                months += 12;
            }

            if (years == 0 && months == 0)
            {
                return "(Less than 1 month)";
            }
            else if (years == 0)
            {
                return $"({months} {(months == 1 ? "month" : "months")})";
            }
            else if (months == 0)
            {
                return $"({years} {(years == 1 ? "Year" : "Years")})";
            }
            else
            {
                return $"({years} {(years == 1 ? "Year" : "Years")} {months} {(months == 1 ? "month" : "months")})";
            }
        }
    }
}