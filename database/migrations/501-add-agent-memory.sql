-- adds the agent_memory table and its index, safe to run more than once (card 501, owner: shankar)
IF OBJECT_ID('agent_memory', 'U') IS NULL
BEGIN
    CREATE TABLE agent_memory (
        id INT IDENTITY(1, 1) NOT NULL,
        member_id INT NOT NULL,
        fact NVARCHAR(80) NOT NULL,
        created_at DATETIME2 NOT NULL CONSTRAINT df_agent_memory_created DEFAULT SYSDATETIME(),
        CONSTRAINT pk_agent_memory PRIMARY KEY (id),
        CONSTRAINT fk_agent_memory_member FOREIGN KEY (member_id) REFERENCES members (id)
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'ix_agent_memory_member' AND object_id = OBJECT_ID('agent_memory'))
BEGIN
    CREATE INDEX ix_agent_memory_member ON agent_memory (member_id, created_at);
END
GO
