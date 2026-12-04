namespace GameHub.Common
{
    public readonly record struct TableEvent(TableAction Action, int Row, int Column = -1, int Button = -1, bool FromPointer = false);
}
