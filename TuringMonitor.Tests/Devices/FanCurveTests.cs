using TuringMonitor.Devices;

namespace TuringMonitor.Tests.Devices;

[TestClass]
public sealed class FanCurveTests
{
	[TestMethod]
	public void DefaultCurveSurvivesRoundTrip()
	{
		FanCurvePoint[] points = FanCurve.Parse(FanCurve.Default);

		Assert.HasCount(FanCurve.PointCount, points);
		Assert.AreEqual(FanCurve.Default, FanCurve.Format(points));
	}

	[TestMethod]
	public void ReadsCustomCurve()
	{
		FanCurvePoint[] points = FanCurve.Parse("40:0 50:30 60:50 70:70 90:100");

		Assert.AreEqual(new FanCurvePoint(40, 0), points[0]);
		Assert.AreEqual(new FanCurvePoint(90, 100), points[4]);
	}

	[TestMethod]
	[DataRow("")]
	[DataRow("garbage")]
	[DataRow("50:25 60:35")]
	[DataRow("50:25 60:35 70:55 80:80 87:101")]
	[DataRow("50:25 50:35 70:55 80:80 87:100")]
	[DataRow("60:25 50:35 70:55 80:80 87:100")]
	[DataRow("50:25 60:35 70:55 80:80 87")]
	[DataRow("50:-1 60:35 70:55 80:80 87:100")]
	public void FallsBackToDefaultForInvalidText(string text)
	{
		CollectionAssert.AreEqual(FanCurve.Parse(FanCurve.Default), FanCurve.Parse(text));
	}

	[TestMethod]
	public void FormatSortsPointsAndSeparatesEqualTemperatures()
	{
		string text = FanCurve.Format([new(70, 55), new(50, 40), new(50, 25), new(50, 30), new(100, 120)]);

		Assert.AreEqual("50:25 51:30 52:40 70:55 100:100", text);
	}
}
