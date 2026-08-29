using System.Linq.Expressions;

namespace Keneesty.BuildingBlocks;

public enum TextFilterOperator { Contains, Equals, StartsWith, EndsWith, DoesNotContain }

public static class GridFiltering
{
    public static IQueryable<T> WhereText<T>(this IQueryable<T> query, Expression<Func<T,string?>> selector, string? value, TextFilterOperator operation=TextFilterOperator.Contains)
    {
        if(string.IsNullOrWhiteSpace(value)) return query;
        var text=value.Trim();var parameter=selector.Parameters[0];var member=selector.Body;
        var notNull=Expression.NotEqual(member,Expression.Constant(null,typeof(string)));
        Expression comparison=operation switch
        {
            TextFilterOperator.Equals=>Expression.Equal(member,Expression.Constant(text)),
            TextFilterOperator.StartsWith=>Expression.Call(member,nameof(string.StartsWith),Type.EmptyTypes,Expression.Constant(text)),
            TextFilterOperator.EndsWith=>Expression.Call(member,nameof(string.EndsWith),Type.EmptyTypes,Expression.Constant(text)),
            TextFilterOperator.DoesNotContain=>Expression.Not(Expression.Call(member,nameof(string.Contains),Type.EmptyTypes,Expression.Constant(text))),
            _=>Expression.Call(member,nameof(string.Contains),Type.EmptyTypes,Expression.Constant(text))
        };
        return query.Where(Expression.Lambda<Func<T,bool>>(Expression.AndAlso(notNull,comparison),parameter));
    }

    public static object Page<T>(IReadOnlyList<T> items,int totalCount,int page,int pageSize)=>new{items,totalCount,page,pageSize,totalPages=(int)Math.Ceiling(totalCount/(double)pageSize)};
    public static int ValidPage(int value)=>Math.Max(1,value);
    public static int ValidPageSize(int value)=>Math.Clamp(value<=0?25:value,10,100);
}
