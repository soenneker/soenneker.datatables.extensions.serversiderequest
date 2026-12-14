using System.Diagnostics.CodeAnalysis;
using Soenneker.DataTables.Dtos.ServerSideRequest;
using Soenneker.Dtos.Filters.ExactMatch;
using Soenneker.Dtos.Options.OrderBy;
using Soenneker.Dtos.RequestDataOptions;
using Soenneker.Enums.SortDirections;
using Soenneker.Extensions.String;
using System;
using System.Collections.Generic;
using System.Diagnostics.Contracts;
using System.Runtime.CompilerServices;

namespace Soenneker.DataTables.Extensions.ServerSideRequest;

/// <summary>
/// A collection of helpful DataTableServerSideRequest extension methods
/// </summary>
public static class DataTableServerSideRequestsExtension
{
    /// <summary>
    /// Converts to request Data Options.
    /// </summary>
    /// <typeparam name="T">Type of value handled by the data table server side requests.</typeparam>
    /// <param name="request">request that defines the request to send.</param>
    /// <returns>The resulting request Data Options.</returns>
    [Pure]
    public static RequestDataOptions ToRequestDataOptions<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] T>(this DataTableServerSideRequest request)
    {
        Dictionary<string, string> map = MapCache<T>.ExternalToInternal;
        var options = new RequestDataOptions
        {
            PageSize = Math.Clamp(request.Length > 0 ? request.Length : 50, 1, 250),
            ContinuationToken = request.ContinuationToken,
            Search = EmptyToNull(request.Search?.Value)
        };

        // ---------- Searchable fields ----------
        if (request.Columns is { Count: > 0 } columns)
        {
            List<string>? searchFields = null;
            List<ExactMatchFilter>? filters = null;
            foreach (DataTableColumnRequest col in columns)
            {
                if (!col.Searchable || col.Data.IsNullOrWhiteSpace())
                    continue;

                string? term = EmptyToNull(col.Search?.Value);
                if ((options.Search == null && term == null) || !MapCache<T>.Searchable.Contains(col.Data))
                    continue;

                string field = map[col.Data];
                if (options.Search != null)
                    (searchFields ??= new List<string>(4)).Add(field);

                if (term != null)
                    (filters ??= new List<ExactMatchFilter>(4)).Add(new ExactMatchFilter { Field = field, Value = term });
            }

            if (options.Search != null)
                options.SearchFields = searchFields;
            options.Filters = filters;
        }

        // ---------- Sorting ----------
        if (request is {Order: {Count: > 0}, Columns.Count: > 0})
        {
            List<OrderByOption>? orderBy = null;

            for (var i = 0; i < request.Order.Count; i++)
            {
                DataTableOrderRequest ord = request.Order[i];

                if (ord.Column < 0 || ord.Column >= request.Columns.Count)
                    continue;

                DataTableColumnRequest col = request.Columns[ord.Column];

                if (!col.Orderable || col.Data.IsNullOrWhiteSpace())
                    continue;

                if (!MapCache<T>.Orderable.Contains(col.Data))
                    continue;

                SortDirection? direction = ParseDirection(ord.Dir);

                if (direction is null)
                    continue;

                orderBy ??= new List<OrderByOption>(4);
                orderBy.Add(new OrderByOption
                {
                    Field = map[col.Data],
                    Direction = direction
                });
            }

            options.OrderBy = orderBy;
        }

        return options;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static string? EmptyToNull(string? s) =>
        s.IsNullOrWhiteSpace() ? null : s;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static SortDirection? ParseDirection(string? dir)
    {
        if (dir is not null && dir.EqualsIgnoreCase("asc"))
            return SortDirection.Asc;

        if (dir is not null && dir.EqualsIgnoreCase("desc"))
            return SortDirection.Desc;

        return null;
    }
}
