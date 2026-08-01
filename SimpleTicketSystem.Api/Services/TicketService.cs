using Microsoft.EntityFrameworkCore;
using SimpleTicketSystem.Api.Dtos;
using SimpleTicketSystem.Api.Models;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Configuration;
using SimpleTicketSystem.Api.Data;
using SimpleTicketSystem.Api.Config;

namespace SimpleTicketSystem.Api.Services;

public class TicketService : ITicketService
{
    private readonly AppDbContext m_Context;
    private readonly TicketWorkflowConfig m_WorkflowConfig;
    private readonly ILogger<TicketService> m_Logger;

    public TicketService(
        AppDbContext Context,
        IOptions<TicketWorkflowConfig> WorkflowConfig,
        ILogger<TicketService> Logger)
    {
        m_Context = Context;
        m_WorkflowConfig = WorkflowConfig.Value;
        m_Logger = Logger;
    }

    public async Task<TicketDetailDto> CreateTicketAsync(CreateTicketRequestDto Request, CancellationToken Ct = default)
    {
        _ValidateInput(Request);

        var t_DependsOnIds = _ParseDependsOnIds(Request.DependsOnIds);
        var t_Status = (!string.IsNullOrWhiteSpace(Request.Status) ? Request.Status : m_WorkflowConfig.DefaultStatus)!;

        if (m_WorkflowConfig.ValidStatuses == null || !m_WorkflowConfig.ValidStatuses.Contains(t_Status, StringComparer.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"Invalid status '{t_Status}'. Valid statuses: {string.Join(", ", m_WorkflowConfig.ValidStatuses ?? new List<string>())}.");
        }

        var t_Ticket = _BuildTicketEntity(Request, t_Status);
        var t_Now = DateTimeOffset.UtcNow;
        t_Ticket.CreatedAt = t_Now;
        t_Ticket.UpdatedAt = t_Now;

        var t_ExecutionStrategy = m_Context.Database.CreateExecutionStrategy();

        await t_ExecutionStrategy.ExecuteAsync(async () =>
        {
            using var t_Transaction = await m_Context.Database.BeginTransactionAsync(Ct);

            try
            {
                m_Context.Tickets.Add(t_Ticket);
                await m_Context.SaveChangesAsync(Ct);

                if (t_DependsOnIds.Count > 0)
                {
                    await _ValidateDependenciesAsync(t_DependsOnIds, t_Ticket.Id, Ct);
                    await _CreateDependencyRecordsAsync(t_Ticket.Id, t_DependsOnIds, Ct);
                }

                await t_Transaction.CommitAsync(Ct);
            }
            catch
            {
                await t_Transaction.RollbackAsync(Ct);
                m_Context.ChangeTracker.Clear();
                throw;
            }
        });

        return _MapToDetailDto(t_Ticket, t_DependsOnIds);
    }

    public async Task<TicketDetailDto> UpdateTicketAsync(int Id, UpdateTicketRequestDto Request, CancellationToken Ct = default)
    {
        var t_Ticket = await m_Context.Tickets
            .Include(T => T.Steps)
            .FirstOrDefaultAsync(T => T.Id == Id, Ct);

        if (t_Ticket == null)
        {
            return null!;
        }

        _ApplyPartialFieldUpdates(t_Ticket, Request);
        _ReplaceStepCollections(t_Ticket, Request);

        var t_NewDependsOnIds = _ParseDependsOnIds(Request.DependsOnIds);

        if (t_NewDependsOnIds.Count > 0)
        {
            await _UpdateDependenciesAsync(t_Ticket.Id, t_NewDependsOnIds, Ct);
        }

        t_Ticket.UpdatedAt = DateTimeOffset.UtcNow;
        await m_Context.SaveChangesAsync(Ct);

        // Load current (updated) dependencies for the response DTO
        var t_DependsOnIds = await m_Context.TicketDependencies
            .Where(D => D.SourceTicketId == t_Ticket.Id)
            .Select(D => D.TargetTicketId)
            .ToListAsync(Ct);

        return _MapToDetailDto(t_Ticket, t_DependsOnIds);
    }

    public async Task<bool> DeleteTicketAsync(int Id, CancellationToken Ct = default)
    {
        var t_Ticket = await m_Context.Tickets
            .FirstOrDefaultAsync(T => T.Id == Id, Ct);

        if (t_Ticket == null)
        {
            throw new TicketNotFoundException(Id);
        }

        var t_DependentIds = await m_Context.TicketDependencies
            .Where(D => D.TargetTicketId == Id)
            .Select(D => D.SourceTicketId)
            .Distinct()
            .ToListAsync(Ct);

        if (t_DependentIds.Count > 0)
        {
            throw new InvalidOperationException(
                $"Cannot delete ticket {Id}. The following tickets depend on it: " +
                $"{string.Join(", ", t_DependentIds.OrderBy(I => I))}");
        }

        m_Context.Tickets.Remove(t_Ticket);
        await m_Context.SaveChangesAsync(Ct);

        return true;
    }

    public async Task<Ticket?> GetByIdAsync(int Id, CancellationToken Ct = default)
    {
        var t_Ticket = await m_Context.Tickets
            .Include(T => T.Steps)
            .Include(T => T.Dependencies)
            .FirstOrDefaultAsync(T => T.Id == Id, Ct);

        if (t_Ticket == null)
        {
            throw new TicketNotFoundException(Id);
        }

        return t_Ticket;
    }

    public async Task<SummaryTicketDto[]> GetAllAsync(string? Status = null, string? Search = null, CancellationToken Ct = default)
    {
        var t_Query = m_Context.Tickets.AsQueryable();

        if (!string.IsNullOrWhiteSpace(Status))
        {
            t_Query = t_Query.Where(T => string.Equals(T.Status, Status, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(Search))
        {
            t_Query = t_Query.Where(T =>
                (T.Name != null && T.Name.Contains(Search)) ||
                (T.Description != null && T.Description.Contains(Search)));
        }

        var t_Tickets = await t_Query.ToListAsync(Ct);
        var t_AllDependencies = await m_Context.TicketDependencies.ToListAsync(Ct);

        var t_Results = t_Tickets.Select(Ticket => new SummaryTicketDto
        {
            Id = Ticket.Id,
            Status = Ticket.Status,
            Name = Ticket.Name,
            Description = Ticket.Description != null && Ticket.Description.Length > 200
                ? Ticket.Description.Substring(0, 200)
                : Ticket.Description,
            DependsOnIds = t_AllDependencies
                .Where(D => D.SourceTicketId == Ticket.Id)
                .Select(D => D.TargetTicketId)
                .ToList()
        }).ToArray();

        return t_Results;
    }

    public async Task<SummaryTicketDto[]> SearchAsync(string Query, CancellationToken Ct = default)
    {
        if (string.IsNullOrWhiteSpace(Query))
        {
            throw new ArgumentException("Search query cannot be null or whitespace.", nameof(Query));
        }

        var t_Queryable = m_Context.Tickets.Where(T =>
            (T.Name != null && T.Name.Contains(Query)) ||
            (T.Description != null && T.Description.Contains(Query)));

        var t_Tickets = await t_Queryable.ToListAsync(Ct);
        var t_AllDependencies = await m_Context.TicketDependencies.ToListAsync(Ct);

        var t_Results = t_Tickets.Select(Ticket => new SummaryTicketDto
        {
            Id = Ticket.Id,
            Status = Ticket.Status,
            Name = Ticket.Name,
            Description = Ticket.Description != null && Ticket.Description.Length > 200
                ? Ticket.Description.Substring(0, 200)
                : Ticket.Description,
            DependsOnIds = t_AllDependencies
                .Where(D => D.SourceTicketId == Ticket.Id)
                .Select(D => D.TargetTicketId)
                .ToList()
        }).ToArray();

        return t_Results;
    }

    public async Task<TicketDetailDto> ChangeStatusAsync(int Id, string NewStatus, CancellationToken Ct = default)
    {
        var t_Ticket = await m_Context.Tickets
            .FirstOrDefaultAsync(T => T.Id == Id, Ct);

        if (t_Ticket == null)
        {
            throw new TicketNotFoundException(Id);
        }

        if (m_WorkflowConfig.ValidStatuses == null || !m_WorkflowConfig.ValidStatuses.Contains(NewStatus, StringComparer.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"Invalid status '{NewStatus}'. Valid statuses are: {string.Join(", ", m_WorkflowConfig.ValidStatuses ?? new List<string>())}");
        }

        var t_Transitions = m_WorkflowConfig.Transitions;
        if (t_Transitions == null)
        {
            throw new InvalidOperationException("No transition rules configured.");
        }

        var t_AllowedTransition = t_Transitions.Find(
            T => string.Equals(T.From, t_Ticket.Status, StringComparison.OrdinalIgnoreCase) &&
                 string.Equals(T.To, NewStatus, StringComparison.OrdinalIgnoreCase));

        if (t_AllowedTransition == null)
        {
            throw new InvalidStatusTransitionException(t_Ticket.Status, NewStatus);
        }

        t_Ticket.Status = NewStatus;
        t_Ticket.UpdatedAt = DateTimeOffset.UtcNow;

        await m_Context.SaveChangesAsync(Ct);

        var t_DependsOnIds = await m_Context.TicketDependencies
            .Where(D => D.SourceTicketId == t_Ticket.Id)
            .Select(D => D.TargetTicketId)
            .ToListAsync(Ct);

        return _MapToDetailDto(t_Ticket, t_DependsOnIds);
    }

    static void _ValidateInput(CreateTicketRequestDto Request)
    {
        if (string.IsNullOrWhiteSpace(Request.Name))
        {
            throw new InvalidOperationException("Name is required and cannot be empty.");
        }

        var t_AllSteps = Request.ImplementationSteps
            ?.Concat(Request.ValidationSteps ?? Enumerable.Empty<StepInputDto>())
            .ToList()
            ?? new List<StepInputDto>();

        var t_InvalidStep = t_AllSteps.Find(Step => string.IsNullOrWhiteSpace(Step.Content));
        if (t_InvalidStep is not null)
        {
            throw new InvalidOperationException("Step content cannot be null or empty.");
        }
    }

    static Ticket _BuildTicketEntity(CreateTicketRequestDto Request, string Status)
    {
        var t_Steps = new List<Step>();

        if (Request.ImplementationSteps != null && Request.ImplementationSteps.Count > 0)
        {
            foreach (var t_Step in Request.ImplementationSteps)
            {
                t_Steps.Add(new ImplementationStep
                {
                    Content = t_Step.Content,
                    RequiredSkills = t_Step.RequiredSkills != null ? string.Join(",", t_Step.RequiredSkills) : null
                });
            }
        }

        if (Request.ValidationSteps != null && Request.ValidationSteps.Count > 0)
        {
            foreach (var t_Step in Request.ValidationSteps)
            {
                t_Steps.Add(new ValidationStep
                {
                    Content = t_Step.Content,
                    RequiredSkills = t_Step.RequiredSkills != null ? string.Join(",", t_Step.RequiredSkills) : null
                });
            }
        }

        return new Ticket
        {
            Status = Status,
            Name = Request.Name,
            Description = Request.Description ?? string.Empty,
            Steps = t_Steps
        };
    }

    static TicketDetailDto _MapToDetailDto(Ticket Ticket, List<int> DependsOnIds)
    {
        var t_ImplementationSteps = Ticket.Steps.Where(S => S is ImplementationStep).Select(Step => new StepDetailDto
        {
            Id = Step.Id,
            Content = Step.Content,
            RequiredSkills = Step.RequiredSkills
        }).ToList();

        var t_ValidationSteps = Ticket.Steps.Where(S => S is ValidationStep).Select(Step => new StepDetailDto
        {
            Id = Step.Id,
            Content = Step.Content,
            RequiredSkills = Step.RequiredSkills
        }).ToList();

        return new TicketDetailDto
        {
            Id = Ticket.Id,
            Status = Ticket.Status,
            Name = Ticket.Name,
            Description = Ticket.Description,
            ImplementationSteps = t_ImplementationSteps,
            ValidationSteps = t_ValidationSteps,
            DependsOnIds = DependsOnIds,
            CreatedAt = Ticket.CreatedAt,
            UpdatedAt = Ticket.UpdatedAt
        };
    }

    static List<int> _ParseDependsOnIds(List<int>? DependsOnIds)
    {
        if (DependsOnIds == null || DependsOnIds.Count == 0)
        {
            return new List<int>();
        }

        var t_ValidIds = DependsOnIds
            .Where(Id => Id > 0)
            .Distinct()
            .OrderBy(Id => Id)
            .ToList();

        return t_ValidIds;
    }

    void _ReplaceStepCollections(Ticket Ticket, UpdateTicketRequestDto Request)
    {
        // Remove all existing steps for this ticket
        foreach (var t_ExistingStep in Ticket.Steps.ToList())
        {
            m_Context.Entry(t_ExistingStep).State = EntityState.Deleted;
        }
        Ticket.Steps.Clear();

        if (Request.ImplementationSteps != null && Request.ImplementationSteps.Count > 0)
        {
            var t_InvalidStep = Request.ImplementationSteps
                .Find(Step => string.IsNullOrWhiteSpace(Step.Content));

            if (t_InvalidStep is not null)
            {
                throw new InvalidOperationException("Step content cannot be null or empty.");
            }

            foreach (var t_StepDto in Request.ImplementationSteps)
            {
                Ticket.Steps.Add(new ImplementationStep
                {
                    TicketId = Ticket.Id,
                    Content = t_StepDto.Content,
                    RequiredSkills = t_StepDto.RequiredSkills != null ? string.Join(",", t_StepDto.RequiredSkills) : null
                });
            }
        }

        if (Request.ValidationSteps != null && Request.ValidationSteps.Count > 0)
        {
            var t_InvalidStep = Request.ValidationSteps
                .Find(Step => string.IsNullOrWhiteSpace(Step.Content));

            if (t_InvalidStep is not null)
            {
                throw new InvalidOperationException("Step content cannot be null or empty.");
            }

            foreach (var t_StepDto in Request.ValidationSteps)
            {
                Ticket.Steps.Add(new ValidationStep
                {
                    TicketId = Ticket.Id,
                    Content = t_StepDto.Content,
                    RequiredSkills = t_StepDto.RequiredSkills != null ? string.Join(",", t_StepDto.RequiredSkills) : null
                });
            }
        }
    }

    async Task _ValidateDependenciesAsync(List<int> DependsOnIds, int NewTicketId, CancellationToken Ct)
    {
        var t_ExistingTicketIds = await m_Context.Tickets.Select(T => T.Id).ToListAsync(Ct);

        foreach (var t_DepId in DependsOnIds)
        {
            if (!t_ExistingTicketIds.Contains(t_DepId))
            {
                throw new InvalidOperationException(
                    $"Dependency ticket ID {t_DepId} does not exist. All dependency IDs must reference existing tickets.");
            }

            if (t_DepId <= 0)
            {
                throw new InvalidOperationException(
                    $"Invalid dependency ticket ID: {t_DepId}. Ticket IDs must be positive integers.");
            }
        }

        var t_CyclePath = await _DetectCircularDependenciesAsync(NewTicketId, DependsOnIds, Ct);
        if (t_CyclePath != null)
        {
            throw new CircularDependencyException(t_CyclePath.ToArray());
        }
    }

    async Task _CreateDependencyRecordsAsync(int SourceTicketId, List<int> TargetIds, CancellationToken Ct)
    {
        foreach (var t_TargetId in TargetIds)
        {
            var t_Dependency = new TicketDependency
            {
                SourceTicketId = SourceTicketId,
                TargetTicketId = t_TargetId
            };

            m_Context.TicketDependencies.Add(t_Dependency);
        }

        await m_Context.SaveChangesAsync(Ct);
    }

    async Task<List<int>?> _DetectCircularDependenciesAsync(
        int NewTicketId,
        IEnumerable<int> ProposedDependencies,
        CancellationToken Ct = default)
    {
        if (ProposedDependencies.Contains(NewTicketId))
        {
            return new List<int> { NewTicketId, NewTicketId };
        }

        var t_Graph = await _BuildDependencyGraphAsync(NewTicketId, ProposedDependencies, Ct);

        var t_Visited = new HashSet<int>();
        var t_RecursionStack = new HashSet<int>();
        var t_Path = new List<int>();
        List<int>? t_CyclePath = null;

        bool HasCycle(int NodeId)
        {
            t_Visited.Add(NodeId);
            t_RecursionStack.Add(NodeId);
            t_Path.Add(NodeId);

            if (t_Graph.TryGetValue(NodeId, out var t_Neighbors))
            {
                foreach (var t_Neighbor in t_Neighbors)
                {
                    if (!t_Visited.Contains(t_Neighbor) && HasCycle(t_Neighbor))
                        return true;

                    if (t_RecursionStack.Contains(t_Neighbor))
                    {
                        var t_CycleStart = t_Path.IndexOf(t_Neighbor);
                        t_CyclePath = t_Path.GetRange(t_CycleStart, t_Path.Count - t_CycleStart)
                            .Append(t_Neighbor).ToList();
                        return true;
                    }
                }
            }

            t_RecursionStack.Remove(NodeId);
            t_Path.RemoveAt(t_Path.Count - 1);
            return false;
        }

        if (HasCycle(NewTicketId))
        {
            return t_CyclePath;
        }

        return null;
    }

    async Task<Dictionary<int, List<int>>> _BuildDependencyGraphAsync(
        int SourceTicketId,
        IEnumerable<int> ProposedDependencies,
        CancellationToken Ct)
    {
        var t_Graph = new Dictionary<int, List<int>>();

        // Exclude existing edges for the source ticket (these are being replaced during update)
        foreach (var t_Dep in await m_Context.TicketDependencies
            .Where(D => D.SourceTicketId != SourceTicketId)
            .ToListAsync(Ct))
        {
            if (!t_Graph.ContainsKey(t_Dep.SourceTicketId))
                t_Graph[t_Dep.SourceTicketId] = new List<int>();
            t_Graph[t_Dep.SourceTicketId].Add(t_Dep.TargetTicketId);
        }

        // Add proposed new edges for the source ticket
        if (!t_Graph.ContainsKey(SourceTicketId))
            t_Graph[SourceTicketId] = new List<int>();
        foreach (var t_DepId in ProposedDependencies)
        {
            t_Graph[SourceTicketId].Add(t_DepId);
        }

        return t_Graph;
    }

    async Task _UpdateDependenciesAsync(int TicketId, List<int> DependsOnIds, CancellationToken Ct)
    {
        var t_ExistingTicketIds = await m_Context.Tickets.Select(T => T.Id).ToListAsync(Ct);

        foreach (var t_DepId in DependsOnIds)
        {
            if (!t_ExistingTicketIds.Contains(t_DepId))
            {
                throw new InvalidOperationException(
                    $"Dependency ticket ID {t_DepId} does not exist. All dependency IDs must reference existing tickets.");
            }

            if (t_DepId == TicketId)
            {
                throw new InvalidOperationException(
                    $"Ticket cannot depend on itself. Dependency ID {t_DepId} is the same as the current ticket ID.");
            }
        }

        var t_ExistingDeps = m_Context.TicketDependencies
            .Where(D => D.SourceTicketId == TicketId);

        m_Context.TicketDependencies.RemoveRange(t_ExistingDeps);

        var t_ExecutionStrategy = m_Context.Database.CreateExecutionStrategy();

        await t_ExecutionStrategy.ExecuteAsync(async () =>
        {
            using var t_DepTransaction = await m_Context.Database.BeginTransactionAsync(Ct);

            try
            {
                await m_Context.SaveChangesAsync(Ct);

                var t_CyclePath = await _DetectCircularDependenciesAsync(TicketId, DependsOnIds, Ct);
                if (t_CyclePath != null)
                {
                    throw new CircularDependencyException(t_CyclePath.ToArray());
                }

                foreach (var t_TargetId in DependsOnIds)
                {
                    var t_Dependency = new TicketDependency
                    {
                        SourceTicketId = TicketId,
                        TargetTicketId = t_TargetId
                    };

                    m_Context.TicketDependencies.Add(t_Dependency);
                }

                await m_Context.SaveChangesAsync(Ct);
                await t_DepTransaction.CommitAsync(Ct);
            }
            catch
            {
                await t_DepTransaction.RollbackAsync(Ct);
                throw;
            }
        });
    }
    void _ApplyPartialFieldUpdates(Ticket Ticket, UpdateTicketRequestDto Request)
    {
        if (!string.IsNullOrWhiteSpace(Request.Name))
        {
            Ticket.Name = Request.Name;
        }

        if (Request.Description != null)
        {
            Ticket.Description = Request.Description;
        }

        if (!string.IsNullOrWhiteSpace(Request.Status))
        {
            if (!m_WorkflowConfig.ValidStatuses!.Contains(Request.Status, StringComparer.OrdinalIgnoreCase))
            {
                var t_ValidList = m_WorkflowConfig.ValidStatuses!;
                throw new InvalidOperationException(
                    $"Invalid status '{Request.Status}'. Valid statuses: {string.Join(", ", t_ValidList)}.");
            }

            Ticket.Status = Request.Status;
        }
    }
}
