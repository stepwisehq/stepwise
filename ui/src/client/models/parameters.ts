import { OperationParameter, OperationURLParameter } from "@azure/core-client";
import {
  AuthLoginDto as AuthLoginDtoMapper,
  AuthRegisterDto as AuthRegisterDtoMapper,
  RunbookCreateDto as RunbookCreateDtoMapper,
  WorkspaceCreateDto as WorkspaceCreateDtoMapper
} from "../models/mappers";

export const contentType: OperationParameter = {
  parameterPath: ["options", "contentType"],
  mapper: {
    defaultValue: "application/json",
    isConstant: true,
    serializedName: "Content-Type",
    type: {
      name: "String"
    }
  }
};

export const body: OperationParameter = {
  parameterPath: "body",
  mapper: AuthLoginDtoMapper
};

export const accept: OperationParameter = {
  parameterPath: "accept",
  mapper: {
    defaultValue: "application/json, text/json",
    isConstant: true,
    serializedName: "Accept",
    type: {
      name: "String"
    }
  }
};

export const $host: OperationURLParameter = {
  parameterPath: "$host",
  mapper: {
    serializedName: "$host",
    required: true,
    type: {
      name: "String"
    }
  },
  skipEncoding: true
};

export const body1: OperationParameter = {
  parameterPath: "body",
  mapper: AuthRegisterDtoMapper
};

export const org: OperationURLParameter = {
  parameterPath: "org",
  mapper: {
    serializedName: "org",
    required: true,
    type: {
      name: "Number"
    }
  }
};

export const workspace: OperationURLParameter = {
  parameterPath: "workspace",
  mapper: {
    serializedName: "workspace",
    required: true,
    type: {
      name: "Number"
    }
  }
};

export const body2: OperationParameter = {
  parameterPath: ["options", "body"],
  mapper: RunbookCreateDtoMapper
};

export const id: OperationURLParameter = {
  parameterPath: "id",
  mapper: {
    serializedName: "id",
    required: true,
    type: {
      name: "Number"
    }
  }
};

export const body3: OperationParameter = {
  parameterPath: ["options", "body"],
  mapper: WorkspaceCreateDtoMapper
};
