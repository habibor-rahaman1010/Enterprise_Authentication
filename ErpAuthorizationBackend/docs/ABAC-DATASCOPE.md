# ABAC and DataScope

ABAC evaluator accepts `UserId`, `BranchId`, `DepartmentId`; Branch/Department claims must be loaded from trusted server-side profile data, never from request payload.

Example:
```sql
DECLARE @P uniqueidentifier=NEWID();
INSERT dbo.AbacPolicies(Id,PermissionKey,Effect,IsActive) VALUES(@P,'Sales.ProformaInvoice.Update','Allow',1);
INSERT dbo.AbacPolicyConditions(PolicyId,SubjectAttribute,[Operator],ExpectedValue) VALUES(@P,'BranchId','Equals','YOUR-BRANCH-GUID');
```
Conditions in a policy are ANDed. A matching Deny overrides. If policies exist, at least one Allow must match; no policies means RBAC-only.

DataScope must be applied by business queries:
- Own: `CreatedByUserId=@CurrentUserId`
- Team: `TeamId=@CurrentTeamId`
- Branch: `BranchId=@CurrentBranchId`
- Company: `CompanyId=@CurrentCompanyId`
- All: no row filter inside tenant/company boundary.

Never accept scope or identity from the Angular request as authoritative.
