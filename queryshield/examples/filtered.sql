SELECT TOP (10) OrderId, IsArchived FROM dbo.SampleOrders ORDER BY OrderId;
UPDATE dbo.SampleOrders SET IsArchived = 1 WHERE OrderId = @OrderId;
DELETE FROM dbo.SampleOrders WHERE OrderId = @OrderId;
