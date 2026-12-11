namespace ClamChart.Layout;

internal readonly record struct StateTimelineSegment(int Row, long Start, long? End, int State, int DataIndex, double Value);
