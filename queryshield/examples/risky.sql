-- Synthetic sample only. Review the findings; do not execute.
SELECT TOP (10) * FROM dbo.SampleOrders WITH (NOLOCK);
UPDATE dbo.SampleOrders SET IsArchived = 1;
DELETE FROM dbo.SampleOrders;
GO
INSERT INTO dbo.SampleOrders VALUES (1, 0);
