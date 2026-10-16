namespace cdotapp.Features.Lookups;

using System.Collections.Generic;

using MediatR;

public record LookupItemDto(string Id, string Name);
public record FilterLookupContainerDto(
    List<LookupItemDto> Companies,
    List<LookupItemDto> Projects,
    List<LookupItemDto> Sections,
    List<LookupItemDto> Tasks
);

// Protected by your global MediatR security framework if needed
public record GetFilterLookupsQuery : IRequest<FilterLookupContainerDto>;
