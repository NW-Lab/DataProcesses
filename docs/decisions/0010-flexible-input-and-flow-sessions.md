# ADR 0010: Flexible inputs and flow execution sessions

**Status:** Accepted

## Context

TextOutput and TextFileOutput accept TS, FS or Vector at a single input. Existing
flexible outputs rely on the connected receiver to select a schema. The Desktop
currently invokes the FlowRunner repeatedly, recreating nodes at each step;
output limits and Start/Stop state must instead last for the user's Flow run.

## Decision

- Extend the existing optional `PortDefinition.SupportedDataSchemas` metadata
  to inputs. A flexible input accepts only its listed schemas. A connection
  between flexible ports must record a schema supported by both. When a fixed
  output is connected, its schema is selected; when both ends are flexible,
  the receiver's Inspector selects it. Flexible output fan-out must still use
  a single schema.
- Add optional `IFlowSessionNodeContext` and `IInputSchemaAwareNodeContext`
  interfaces. Nodes can use them to retain node-owned state across steps and
  resolve an incoming connection schema. Existing nodes and Add-ins do not
  need to implement or consume either interface.
- `FlowExecutionSession` owns state for one flow, isolates it by node ID and
  state type, and disposes it when the host ends the execution session.
  The original `FlowRunner.RunAsync` overload remains a standalone single
  step. Desktop explicitly creates one session per user-initiated Flow run.
- TextOutput retains the old StreamOutputTS type ID and input port. Loading
  maps old StreamOutputFS and StreamOutputVector type IDs to TextOutput while
  retaining connection schemas and settings.

## Compatibility

The public changes are additive; existing port definitions without input
`SupportedDataSchemas` and nodes that do not use the optional interfaces
continue to behave as before. Inputs opting in to supported schemas reject
unspecified or incompatible source schemas rather than accepting arbitrary
Fast Stream data. The built-in Add-in advances to 0.5.0. Flow schema version
remains 1; aliases are persisted as the current type ID on the next save.
TS and FS remain distinct as specified by ADR 0005.

## Consequences

Hosts other than Desktop may keep calling the original single-step runner.
To preserve session state across steps they must create and dispose an
explicit `FlowExecutionSession`. A session must not be shared between flows
or disposed while its nodes are processing packets.
