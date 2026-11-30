namespace WorkplaceOps.Domain.Events;

public enum BusinessEventType
{
    EmployeeCountChanged = 1, 
    IndustryChanged = 2,
    LocationCountChanged = 3,
    RemoteEmployeesStatusChanged = 4,
    UnionizedEmployeesStatusChanged = 5
}

// Each enumeration member represents a specific change that can occur within a business
// Actual business event types to be defined later in the project
