using System.Linq.Expressions;
using SqlSugar;

namespace AppZC.MgnDu.Core.Extensions;

public static class ExpressionExtensions
{
    /// <summary>
    /// 逻辑与 &&
    /// </summary>
    /// <param name="expr1"></param>
    /// <param name="expr2"></param>
    /// <typeparam name="T"></typeparam>
    /// <returns></returns>
    public static Expression<Func<T, bool>> AndAlso<T>(
        this Expression<Func<T, bool>> expr1,
        Expression<Func<T, bool>> expr2)
    {
        var parameter = Expression.Parameter(typeof(T), "x");

        var body = Expression.AndAlso(
            ReplaceParameter(expr1.Body, expr1.Parameters[0], parameter),
            ReplaceParameter(expr2.Body, expr2.Parameters[0], parameter));

        return Expression.Lambda<Func<T, bool>>(body, parameter);
    }


    public static Expression<Func<T, bool>>  OrElse<T>(this Expression<Func<T,bool>> expr1, Expression<Func<T,bool>> expr2)
    {

        var parameter = Expression.Parameter(typeof(T),"x");

        BinaryExpression expression = Expression.OrElse(ReplaceParameter(expr1.Body,expr1.Parameters[0],parameter),
            ReplaceParameter(expr2.Body,expr2.Parameters[0],parameter));
        return Expression.Lambda<Func<T,bool>>(expression, parameter);
    }


    private static Expression ReplaceParameter(Expression body, ParameterExpression toReplace, ParameterExpression replaceWith)
    {
        return new ParameterReplacer(toReplace, replaceWith).Visit(body);
    }

    private class ParameterReplacer : ExpressionVisitor
    {
        private readonly ParameterExpression _oldParam;
        private readonly ParameterExpression _newParam;

        public ParameterReplacer(ParameterExpression oldParam, ParameterExpression newParam)
        {
            _oldParam = oldParam;
            _newParam = newParam;
        }

        protected override Expression VisitParameter(ParameterExpression node)
        {
            return node == _oldParam ? _newParam : base.VisitParameter(node);
        }
    }
}