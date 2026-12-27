using System;
using System.Collections.Generic;
using System.Text;

namespace TaskMind.DomainLayers.Enums
{
    public enum ProjectStorageProvider
    {
        GoogleDrive,
        Local
    }

    public enum ProjectEnvironmentType
    {
        Dev,
        Test,
        Product
    }

    public enum RevisionReviewResult
    {
        Approved,
        Rejected
    }

    public enum LocalWorkspaceStatus
    {
        Active,
        Revoked
    }
}
