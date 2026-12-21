import { randomUUID } from "crypto";

export type InputValue = string | number | boolean;

const newId = () => randomUUID().replace(/-/g, "");

const port = (name: string, description: string) => ({
  Id: newId(), Name: name, Description: description,
  UsingDefaultValue: false, Level: 2, UseLevels: false, KeepListStructure: false,
});

function inputNode(value: InputValue) {
  const [type, nodeType] = typeof value === "number" ? ["DoubleInput", "NumberInputNode"]
    : typeof value === "boolean" ? ["BoolSelector", "BooleanInputNode"]
    : ["StringInput", "StringInputNode"];
  return {
    ConcreteType: `CoreNodeModels.Input.${type}, CoreNodeModels`,
    NodeType: nodeType,
    ...(typeof value === "number" ? { NumberType: "Double" } : {}),
    InputValue: value,
    Id: newId(),
    Inputs: [],
    Outputs: [port("", typeof value === "number" ? "Double" : typeof value === "boolean" ? "Boolean" : "String")],
    Replication: "Disabled",
    Description: "",
  };
}

/** A graph with one Python node. Each input becomes a named input node wired to IN[0], IN[1], ... */
export function buildPythonGraph(name: string, code: string, engine: string,
  inputs: { name: string; value: InputValue }[]) {
  const inputNodes = inputs.map((input) => inputNode(input.value));
  const python = {
    ConcreteType: "PythonNodeModels.PythonNode, PythonNodeModels",
    Code: code,
    Engine: engine,
    VariableInputPorts: true,
    NodeType: "PythonScriptNode",
    Id: newId(),
    Inputs: inputs.map((_, i) => port(`IN[${i}]`, `Input #${i}`)),
    Outputs: [port("OUT", "Result of the python script")],
    Replication: "Disabled",
    Description: "Runs an embedded Python script.",
  };
  const view = (id: string, label: string, x: number, y: number, isInput: boolean) => ({
    Id: id, Name: label, IsSetAsInput: isInput, IsSetAsOutput: !isInput,
    Excluded: false, ShowGeometry: true, X: x, Y: y,
  });
  return {
    Uuid: randomUUID(),
    IsCustomNode: false,
    Description: "",
    Name: name,
    ElementResolver: { ResolutionMap: {} },
    Inputs: [],
    Outputs: [],
    Nodes: [...inputNodes, python],
    Connectors: inputNodes.map((node, i) => ({
      Start: node.Outputs[0].Id, End: python.Inputs[i].Id, Id: newId(), IsHidden: "False",
    })),
    Dependencies: [],
    NodeLibraryDependencies: [],
    Bindings: [],
    View: {
      Dynamo: {
        ScaleFactor: 1.0, HasRunWithoutCrash: false, IsVisibleInDynamoLibrary: true,
        Version: "3.4.1.7055", RunType: "Manual", RunPeriod: "1000",
      },
      Camera: {
        Name: "_Background Preview", EyeX: -17, EyeY: 24, EyeZ: 50,
        LookX: 12, LookY: -13, LookZ: -58, UpX: 0, UpY: 1, UpZ: 0,
      },
      ConnectorPins: [],
      NodeViews: [
        ...inputNodes.map((node, i) => view(node.Id, inputs[i].name, 0, i * 130, true)),
        view(python.Id, "Python Script", 400, 0, false),
      ],
      Annotations: [],
      X: 0, Y: 0, Zoom: 1.0,
    },
  };
}

/** What a graph contains, without the layout data. */
export function describeGraph(graph: any) {
  const views = new Map<string, any>((graph.View?.NodeViews ?? []).map((v: any) => [v.Id, v]));
  return (graph.Nodes ?? []).map((node: any) => ({
    id: node.Id,
    name: views.get(node.Id)?.Name ?? node.NodeType,
    type: node.FunctionSignature ?? String(node.ConcreteType).split(",")[0],
    isInput: views.get(node.Id)?.IsSetAsInput || undefined,
    isOutput: views.get(node.Id)?.IsSetAsOutput || undefined,
    value: node.InputValue ?? undefined,
    code: node.Code,
  }));
}

/** Turns { "node name or id": value } into the node updates Dynamo expects. */
export function resolveInputs(graph: any, inputs: Record<string, InputValue>) {
  const nodes = describeGraph(graph);
  return Object.entries(inputs).map(([key, value]) => {
    const byId = nodes.filter((n: any) => n.id === key);
    const matches = byId.length ? byId : nodes.filter((n: any) => n.name === key);
    if (matches.length !== 1) {
      const names = nodes.filter((n: any) => n.isInput || n.value !== undefined).map((n: any) => n.name);
      throw new Error(`${matches.length} nodes are called '${key}'. Inputs in this graph: ${names.join(", ") || "none"}`);
    }
    const isCodeBlock = String(matches[0].type).endsWith("CodeBlockNodeModel");
    return { Id: matches[0].id, Name: isCodeBlock ? "Code" : "Value", Value: String(value) };
  });
}
