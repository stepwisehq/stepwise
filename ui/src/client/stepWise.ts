import * as coreClient from "@azure/core-client";
import * as Parameters from "./models/parameters";
import * as Mappers from "./models/mappers";
import {
  StepWiseOptionalParams,
  AuthLoginDto,
  AuthLoginOptionalParams,
  AuthLoginResponse,
  AuthLogoutOptionalParams,
  AuthLogoutResponse,
  AuthRegisterDto,
  AuthRegisterOptionalParams,
  AuthRegisterResponse,
  AuthEmailConfirmOptionalParams,
  AuthEmailConfirmResponse,
  AuthPasswordForgotOptionalParams,
  AuthPasswordForgotResponse,
  AuthPasswordResetOptionalParams,
  AuthPasswordResetResponse,
  DocPublishOptionalParams,
  DocPublishResponse,
  DocAttachmentCreateOptionalParams,
  DocAttachmentCreateResponse,
  FileGetOptionalParams,
  FileCreateInOrgOptionalParams,
  FileCreateInOrgResponse,
  WorkflowGetOptionalParams,
  WorkflowGetResponse,
  WorkflowCreateDto,
  WorkflowUpdateOptionalParams,
  WorkflowUpdateResponse,
  WorkflowCreateOptionalParams,
  WorkflowCreateResponse,
  ExecutionCreateOptionalParams,
  ExecutionCreateResponse,
  ExecutionGetOptionalParams,
  ExecutionGetResponse,
  ResponseCreateDto,
  ExecutionResponseCreateOptionalParams,
  ExecutionResponseCreateResponse,
  TaskListOptionalParams,
  TaskListResponse,
  ExecutionAttachmentCreateOptionalParams,
  ExecutionAttachmentCreateResponse,
  ExecutionAttachmentListOptionalParams,
  ExecutionAttachmentListResponse,
  ExecutionStepAttachmentCreateOptionalParams,
  ExecutionStepAttachmentCreateResponse,
  ExecutionStepAttachmentListOptionalParams,
  ExecutionStepAttachmentListResponse,
  OrgGetByIdOptionalParams,
  OrgGetByIdResponse,
  RunbookListByOrgOptionalParams,
  RunbookListByOrgResponse,
  RunbookListByOrgAndWorkspaceOptionalParams,
  RunbookListByOrgAndWorkspaceResponse,
  RunbookCreateDto,
  RunbookCreateOptionalParams,
  RunbookCreateResponse,
  RunbookGetOptionalParams,
  RunbookGetResponse,
  RunbookUpdateDto,
  RunbookUpdateOptionalParams,
  RunbookUpdateResponse,
  RunbookDeleteOptionalParams,
  RunbookPathOptionalParams,
  RunbookMoveDto,
  RunbookMoveOptionalParams,
  RunbookMoveResponse,
  RunbookExecuteOptionalParams,
  RunbookExecuteResponse,
  RunbookExecutionGetOptionalParams,
  RunbookExecutionGetResponse,
  RunbookExecutionListOptionalParams,
  RunbookExecutionListResponse,
  RunbookPublishOptionalParams,
  RunbookPublishResponse,
  RunbookSearchOptionalParams,
  RunbookSearchResponse,
  WorkspaceListOptionalParams,
  WorkspaceListResponse,
  WorkspaceCreateDto,
  WorkspaceCreateOptionalParams,
  WorkspaceCreateResponse,
  WorkspaceGetOptionalParams,
  WorkspaceGetResponse,
  WorkspaceUpdateOptionalParams
} from "./models";

export class StepWise extends coreClient.ServiceClient {
  $host: string;
  apiVersion: string;

  /**
   * Initializes a new instance of the StepWise class.
   * @param $host server parameter
   * @param options The parameter options
   */
  constructor($host: string, options?: StepWiseOptionalParams) {
    if ($host === undefined) {
      throw new Error("'$host' cannot be null");
    }

    // Initializing default values for options
    if (!options) {
      options = {};
    }
    const defaults: StepWiseOptionalParams = {
      requestContentType: "application/json; charset=utf-8"
    };

    const packageDetails = `azsdk-js-stepWise/1.0.0-beta.1`;
    const userAgentPrefix =
      options.userAgentOptions && options.userAgentOptions.userAgentPrefix
        ? `${options.userAgentOptions.userAgentPrefix} ${packageDetails}`
        : `${packageDetails}`;

    const optionsWithDefaults = {
      ...defaults,
      ...options,
      userAgentOptions: {
        userAgentPrefix
      },
      endpoint: options.endpoint ?? options.baseUri ?? "{$host}"
    };
    super(optionsWithDefaults);
    // Parameter assignments
    this.$host = $host;

    // Assigning values to Constant parameters
    this.apiVersion = options.apiVersion || "1";
  }

  /**
   * @param body
   * @param options The options parameters.
   */
  authLogin(
    body: AuthLoginDto,
    options?: AuthLoginOptionalParams
  ): Promise<AuthLoginResponse> {
    return this.sendOperationRequest({ body, options }, authLoginOperationSpec);
  }

  /** @param options The options parameters. */
  authLogout(options?: AuthLogoutOptionalParams): Promise<AuthLogoutResponse> {
    return this.sendOperationRequest({ options }, authLogoutOperationSpec);
  }

  /**
   * @param body
   * @param options The options parameters.
   */
  authRegister(
    body: AuthRegisterDto,
    options?: AuthRegisterOptionalParams
  ): Promise<AuthRegisterResponse> {
    return this.sendOperationRequest(
      { body, options },
      authRegisterOperationSpec
    );
  }

  /**
   * @param userId
   * @param code
   * @param options The options parameters.
   */
  authEmailConfirm(
    userId: string,
    code: string,
    options?: AuthEmailConfirmOptionalParams
  ): Promise<AuthEmailConfirmResponse> {
    return this.sendOperationRequest(
      { userId, code, options },
      authEmailConfirmOperationSpec
    );
  }

  /**
   * @param email
   * @param options The options parameters.
   */
  authPasswordForgot(
    email: string,
    options?: AuthPasswordForgotOptionalParams
  ): Promise<AuthPasswordForgotResponse> {
    return this.sendOperationRequest(
      { email, options },
      authPasswordForgotOperationSpec
    );
  }

  /**
   * @param email
   * @param code
   * @param password
   * @param options The options parameters.
   */
  authPasswordReset(
    email: string,
    code: string,
    password: string,
    options?: AuthPasswordResetOptionalParams
  ): Promise<AuthPasswordResetResponse> {
    return this.sendOperationRequest(
      { email, code, password, options },
      authPasswordResetOperationSpec
    );
  }

  /**
   * @param id
   * @param org
   * @param options The options parameters.
   */
  docPublish(
    id: string,
    org: number,
    options?: DocPublishOptionalParams
  ): Promise<DocPublishResponse> {
    return this.sendOperationRequest(
      { id, org, options },
      docPublishOperationSpec
    );
  }

  /**
   * @param orgId
   * @param docId
   * @param contentType
   * @param contentLength
   * @param options The options parameters.
   */
  docAttachmentCreate(
    orgId: number,
    docId: string,
    contentType: string,
    contentLength: number,
    options?: DocAttachmentCreateOptionalParams
  ): Promise<DocAttachmentCreateResponse> {
    return this.sendOperationRequest(
      { orgId, docId, contentType, contentLength, options },
      docAttachmentCreateOperationSpec
    );
  }

  /**
   * @param id
   * @param contentType
   * @param contentLength
   * @param options The options parameters.
   */
  fileGet(
    id: string,
    contentType: string,
    contentLength: number,
    options?: FileGetOptionalParams
  ): Promise<void> {
    return this.sendOperationRequest(
      { id, contentType, contentLength, options },
      fileGetOperationSpec
    );
  }

  /**
   * @param orgId
   * @param contentType
   * @param contentLength
   * @param options The options parameters.
   */
  fileCreateInOrg(
    orgId: number,
    contentType: string,
    contentLength: number,
    options?: FileCreateInOrgOptionalParams
  ): Promise<FileCreateInOrgResponse> {
    return this.sendOperationRequest(
      { orgId, contentType, contentLength, options },
      fileCreateInOrgOperationSpec
    );
  }

  /**
   * @param orgId
   * @param id
   * @param options The options parameters.
   */
  workflowGet(
    orgId: number,
    id: string,
    options?: WorkflowGetOptionalParams
  ): Promise<WorkflowGetResponse> {
    return this.sendOperationRequest(
      { orgId, id, options },
      workflowGetOperationSpec
    );
  }

  /**
   * @param orgId
   * @param id
   * @param body
   * @param options The options parameters.
   */
  workflowUpdate(
    orgId: number,
    id: string,
    body: WorkflowCreateDto,
    options?: WorkflowUpdateOptionalParams
  ): Promise<WorkflowUpdateResponse> {
    return this.sendOperationRequest(
      { orgId, id, body, options },
      workflowUpdateOperationSpec
    );
  }

  /**
   * @param orgId
   * @param body
   * @param options The options parameters.
   */
  workflowCreate(
    orgId: number,
    body: WorkflowCreateDto,
    options?: WorkflowCreateOptionalParams
  ): Promise<WorkflowCreateResponse> {
    return this.sendOperationRequest(
      { orgId, body, options },
      workflowCreateOperationSpec
    );
  }

  /**
   * @param orgId
   * @param id
   * @param options The options parameters.
   */
  executionCreate(
    orgId: number,
    id: string,
    options?: ExecutionCreateOptionalParams
  ): Promise<ExecutionCreateResponse> {
    return this.sendOperationRequest(
      { orgId, id, options },
      executionCreateOperationSpec
    );
  }

  /**
   * @param orgId
   * @param id
   * @param options The options parameters.
   */
  executionGet(
    orgId: number,
    id: string,
    options?: ExecutionGetOptionalParams
  ): Promise<ExecutionGetResponse> {
    return this.sendOperationRequest(
      { orgId, id, options },
      executionGetOperationSpec
    );
  }

  /**
   * @param orgId
   * @param executionId
   * @param body
   * @param options The options parameters.
   */
  executionResponseCreate(
    orgId: number,
    executionId: string,
    body: ResponseCreateDto,
    options?: ExecutionResponseCreateOptionalParams
  ): Promise<ExecutionResponseCreateResponse> {
    return this.sendOperationRequest(
      { orgId, executionId, body, options },
      executionResponseCreateOperationSpec
    );
  }

  /**
   * @param orgId
   * @param options The options parameters.
   */
  taskList(
    orgId: number,
    options?: TaskListOptionalParams
  ): Promise<TaskListResponse> {
    return this.sendOperationRequest({ orgId, options }, taskListOperationSpec);
  }

  /**
   * @param orgId
   * @param executionId
   * @param contentType
   * @param contentLength
   * @param options The options parameters.
   */
  executionAttachmentCreate(
    orgId: number,
    executionId: string,
    contentType: string,
    contentLength: number,
    options?: ExecutionAttachmentCreateOptionalParams
  ): Promise<ExecutionAttachmentCreateResponse> {
    return this.sendOperationRequest(
      { orgId, executionId, contentType, contentLength, options },
      executionAttachmentCreateOperationSpec
    );
  }

  /**
   * @param orgId
   * @param executionId
   * @param options The options parameters.
   */
  executionAttachmentList(
    orgId: number,
    executionId: string,
    options?: ExecutionAttachmentListOptionalParams
  ): Promise<ExecutionAttachmentListResponse> {
    return this.sendOperationRequest(
      { orgId, executionId, options },
      executionAttachmentListOperationSpec
    );
  }

  /**
   * @param orgId
   * @param executionId
   * @param stepId
   * @param contentType
   * @param contentLength
   * @param options The options parameters.
   */
  executionStepAttachmentCreate(
    orgId: number,
    executionId: string,
    stepId: string,
    contentType: string,
    contentLength: number,
    options?: ExecutionStepAttachmentCreateOptionalParams
  ): Promise<ExecutionStepAttachmentCreateResponse> {
    return this.sendOperationRequest(
      { orgId, executionId, stepId, contentType, contentLength, options },
      executionStepAttachmentCreateOperationSpec
    );
  }

  /**
   * @param orgId
   * @param executionId
   * @param stepId
   * @param options The options parameters.
   */
  executionStepAttachmentList(
    orgId: number,
    executionId: string,
    stepId: string,
    options?: ExecutionStepAttachmentListOptionalParams
  ): Promise<ExecutionStepAttachmentListResponse> {
    return this.sendOperationRequest(
      { orgId, executionId, stepId, options },
      executionStepAttachmentListOperationSpec
    );
  }

  /**
   * @param id
   * @param options The options parameters.
   */
  orgGetById(
    id: number,
    options?: OrgGetByIdOptionalParams
  ): Promise<OrgGetByIdResponse> {
    return this.sendOperationRequest({ id, options }, orgGetByIdOperationSpec);
  }

  /**
   * List Runbooks by Org
   * @param org
   * @param options The options parameters.
   */
  runbookListByOrg(
    org: number,
    options?: RunbookListByOrgOptionalParams
  ): Promise<RunbookListByOrgResponse> {
    return this.sendOperationRequest(
      { org, options },
      runbookListByOrgOperationSpec
    );
  }

  /**
   * List Runbooks by Org and Workspace
   * @param org
   * @param workspace
   * @param options The options parameters.
   */
  runbookListByOrgAndWorkspace(
    org: number,
    workspace: number,
    options?: RunbookListByOrgAndWorkspaceOptionalParams
  ): Promise<RunbookListByOrgAndWorkspaceResponse> {
    return this.sendOperationRequest(
      { org, workspace, options },
      runbookListByOrgAndWorkspaceOperationSpec
    );
  }

  /**
   * Create Runbook in Org and Workspace
   * @param org
   * @param workspace
   * @param body
   * @param options The options parameters.
   */
  runbookCreate(
    org: number,
    workspace: number,
    body: RunbookCreateDto,
    options?: RunbookCreateOptionalParams
  ): Promise<RunbookCreateResponse> {
    return this.sendOperationRequest(
      { org, workspace, body, options },
      runbookCreateOperationSpec
    );
  }

  /**
   * Get Runbook by Id
   * @param id
   * @param options The options parameters.
   */
  runbookGet(
    id: string,
    options?: RunbookGetOptionalParams
  ): Promise<RunbookGetResponse> {
    return this.sendOperationRequest({ id, options }, runbookGetOperationSpec);
  }

  /**
   * Update Runbook
   * @param id
   * @param body
   * @param options The options parameters.
   */
  runbookUpdate(
    id: string,
    body: RunbookUpdateDto,
    options?: RunbookUpdateOptionalParams
  ): Promise<RunbookUpdateResponse> {
    return this.sendOperationRequest(
      { id, body, options },
      runbookUpdateOperationSpec
    );
  }

  /**
   * Delete Runbook
   * @param id
   * @param options The options parameters.
   */
  runbookDelete(
    id: string,
    options?: RunbookDeleteOptionalParams
  ): Promise<void> {
    return this.sendOperationRequest(
      { id, options },
      runbookDeleteOperationSpec
    );
  }

  /**
   * Delete Runbook
   * @param id
   * @param options The options parameters.
   */
  runbookPath(id: string, options?: RunbookPathOptionalParams): Promise<void> {
    return this.sendOperationRequest({ id, options }, runbookPathOperationSpec);
  }

  /**
   * Move Runbook
   * @param id
   * @param body
   * @param options The options parameters.
   */
  runbookMove(
    id: string,
    body: RunbookMoveDto,
    options?: RunbookMoveOptionalParams
  ): Promise<RunbookMoveResponse> {
    return this.sendOperationRequest(
      { id, body, options },
      runbookMoveOperationSpec
    );
  }

  /**
   * Execute Runbook
   * @param org
   * @param id
   * @param options The options parameters.
   */
  runbookExecute(
    org: number,
    id: string,
    options?: RunbookExecuteOptionalParams
  ): Promise<RunbookExecuteResponse> {
    return this.sendOperationRequest(
      { org, id, options },
      runbookExecuteOperationSpec
    );
  }

  /**
   * Get Runbook Execution
   * @param org
   * @param executionId
   * @param id
   * @param options The options parameters.
   */
  runbookExecutionGet(
    org: number,
    executionId: string,
    id: string,
    options?: RunbookExecutionGetOptionalParams
  ): Promise<RunbookExecutionGetResponse> {
    return this.sendOperationRequest(
      { org, executionId, id, options },
      runbookExecutionGetOperationSpec
    );
  }

  /**
   * List Runbook Executions
   * @param org
   * @param id
   * @param options The options parameters.
   */
  runbookExecutionList(
    org: number,
    id: string,
    options?: RunbookExecutionListOptionalParams
  ): Promise<RunbookExecutionListResponse> {
    return this.sendOperationRequest(
      { org, id, options },
      runbookExecutionListOperationSpec
    );
  }

  /**
   * Publish Runbook
   * @param org
   * @param id
   * @param options The options parameters.
   */
  runbookPublish(
    org: number,
    id: string,
    options?: RunbookPublishOptionalParams
  ): Promise<RunbookPublishResponse> {
    return this.sendOperationRequest(
      { org, id, options },
      runbookPublishOperationSpec
    );
  }

  /**
   * Search Runbooks
   * @param org
   * @param search
   * @param options The options parameters.
   */
  runbookSearch(
    org: number,
    search: string,
    options?: RunbookSearchOptionalParams
  ): Promise<RunbookSearchResponse> {
    return this.sendOperationRequest(
      { org, search, options },
      runbookSearchOperationSpec
    );
  }

  /**
   * List Workspaces by Org
   * @param org
   * @param options The options parameters.
   */
  workspaceList(
    org: number,
    options?: WorkspaceListOptionalParams
  ): Promise<WorkspaceListResponse> {
    return this.sendOperationRequest(
      { org, options },
      workspaceListOperationSpec
    );
  }

  /**
   * Create Workspace in Org
   * @param org
   * @param body
   * @param options The options parameters.
   */
  workspaceCreate(
    org: number,
    body: WorkspaceCreateDto,
    options?: WorkspaceCreateOptionalParams
  ): Promise<WorkspaceCreateResponse> {
    return this.sendOperationRequest(
      { org, body, options },
      workspaceCreateOperationSpec
    );
  }

  /**
   * Get Workspace by Id
   * @param id
   * @param options The options parameters.
   */
  workspaceGet(
    id: number,
    options?: WorkspaceGetOptionalParams
  ): Promise<WorkspaceGetResponse> {
    return this.sendOperationRequest(
      { id, options },
      workspaceGetOperationSpec
    );
  }

  /**
   * Update Workspace by Id
   * @param id
   * @param options The options parameters.
   */
  workspaceUpdate(
    id: number,
    options?: WorkspaceUpdateOptionalParams
  ): Promise<void> {
    return this.sendOperationRequest(
      { id, options },
      workspaceUpdateOperationSpec
    );
  }
}
// Operation Specifications
const serializer = coreClient.createSerializer(Mappers, /* isXml */ false);

const authLoginOperationSpec: coreClient.OperationSpec = {
  path: "/api/v{apiVersion}/auth/login",
  httpMethod: "POST",
  responses: {
    200: {
      bodyMapper: Mappers.UserDto
    },
    401: {
      bodyMapper: { type: { name: "Boolean" } }
    },
    default: {
      bodyMapper: Mappers.ErrorDto
    }
  },
  requestBody: Parameters.body,
  urlParameters: [Parameters.$host, Parameters.apiVersion],
  headerParameters: [Parameters.contentType, Parameters.accept],
  mediaType: "json",
  serializer
};
const authLogoutOperationSpec: coreClient.OperationSpec = {
  path: "/api/v{apiVersion}/auth/logout",
  httpMethod: "POST",
  responses: {
    200: {
      bodyMapper: { type: { name: "Boolean" } }
    }
  },
  urlParameters: [Parameters.$host, Parameters.apiVersion],
  headerParameters: [Parameters.accept],
  serializer
};
const authRegisterOperationSpec: coreClient.OperationSpec = {
  path: "/api/v{apiVersion}/auth/registration",
  httpMethod: "POST",
  responses: {
    201: {
      bodyMapper: { type: { name: "Boolean" } }
    },
    default: {
      bodyMapper: Mappers.ErrorDto
    }
  },
  requestBody: Parameters.body1,
  urlParameters: [Parameters.$host, Parameters.apiVersion],
  headerParameters: [Parameters.contentType, Parameters.accept],
  mediaType: "json",
  serializer
};
const authEmailConfirmOperationSpec: coreClient.OperationSpec = {
  path: "/api/v{apiVersion}/auth/registration/confirmation",
  httpMethod: "GET",
  responses: {
    200: {
      bodyMapper: { type: { name: "Boolean" } }
    },
    default: {
      bodyMapper: Mappers.ErrorDto
    }
  },
  queryParameters: [Parameters.userId, Parameters.code],
  urlParameters: [Parameters.$host, Parameters.apiVersion],
  headerParameters: [Parameters.accept],
  serializer
};
const authPasswordForgotOperationSpec: coreClient.OperationSpec = {
  path: "/api/v{apiVersion}/auth/password/forgot",
  httpMethod: "POST",
  responses: {
    200: {
      bodyMapper: { type: { name: "Boolean" } }
    }
  },
  queryParameters: [Parameters.email],
  urlParameters: [Parameters.$host, Parameters.apiVersion],
  headerParameters: [Parameters.accept],
  serializer
};
const authPasswordResetOperationSpec: coreClient.OperationSpec = {
  path: "/api/v{apiVersion}/auth/password/reset",
  httpMethod: "POST",
  responses: {
    200: {
      bodyMapper: { type: { name: "Boolean" } }
    }
  },
  queryParameters: [Parameters.code, Parameters.email, Parameters.password],
  urlParameters: [Parameters.$host, Parameters.apiVersion],
  headerParameters: [Parameters.accept],
  serializer
};
const docPublishOperationSpec: coreClient.OperationSpec = {
  path: "/api/v{apiVersion}/orgs/{org}/docs/{id}/publication",
  httpMethod: "POST",
  responses: {
    200: {
      bodyMapper: { type: { name: "Boolean" } }
    }
  },
  urlParameters: [
    Parameters.$host,
    Parameters.apiVersion,
    Parameters.id,
    Parameters.org
  ],
  headerParameters: [Parameters.accept],
  serializer
};
const docAttachmentCreateOperationSpec: coreClient.OperationSpec = {
  path: "/api/v{apiVersion}/orgs/{orgId}/docs/{docId}/attachments",
  httpMethod: "POST",
  responses: {
    200: {
      bodyMapper: Mappers.FileInfoDto
    }
  },
  requestBody: Parameters.data,
  urlParameters: [
    Parameters.$host,
    Parameters.apiVersion,
    Parameters.orgId,
    Parameters.docId
  ],
  headerParameters: [
    Parameters.accept1,
    Parameters.contentType1,
    Parameters.contentLength,
    Parameters.xSwFilename
  ],
  mediaType: "binary",
  serializer
};
const fileGetOperationSpec: coreClient.OperationSpec = {
  path: "/f/{id}",
  httpMethod: "GET",
  responses: { 200: {} },
  urlParameters: [Parameters.$host, Parameters.apiVersion, Parameters.id],
  headerParameters: [
    Parameters.contentType1,
    Parameters.contentLength,
    Parameters.xSwFilename
  ],
  mediaType: "binary",
  serializer
};
const fileCreateInOrgOperationSpec: coreClient.OperationSpec = {
  path: "/api/v{apiVersion}/orgs/{orgId}/files",
  httpMethod: "POST",
  responses: {
    200: {
      bodyMapper: Mappers.FileInfoDto
    }
  },
  requestBody: Parameters.data,
  urlParameters: [Parameters.$host, Parameters.apiVersion, Parameters.orgId],
  headerParameters: [
    Parameters.accept1,
    Parameters.contentType1,
    Parameters.contentLength,
    Parameters.xSwFilename
  ],
  mediaType: "binary",
  serializer
};
const workflowGetOperationSpec: coreClient.OperationSpec = {
  path: "/api/v{apiVersion}/orgs/{orgId}/workflows/{id}",
  httpMethod: "POST",
  responses: {
    200: {
      bodyMapper: Mappers.WorkflowDto
    }
  },
  urlParameters: [
    Parameters.$host,
    Parameters.apiVersion,
    Parameters.id,
    Parameters.orgId
  ],
  headerParameters: [Parameters.accept],
  serializer
};
const workflowUpdateOperationSpec: coreClient.OperationSpec = {
  path: "/api/v{apiVersion}/orgs/{orgId}/workflows/{id}",
  httpMethod: "PUT",
  responses: {
    200: {
      bodyMapper: Mappers.WorkflowDto
    }
  },
  requestBody: Parameters.body2,
  urlParameters: [
    Parameters.$host,
    Parameters.apiVersion,
    Parameters.id,
    Parameters.orgId
  ],
  headerParameters: [Parameters.contentType, Parameters.accept],
  mediaType: "json",
  serializer
};
const workflowCreateOperationSpec: coreClient.OperationSpec = {
  path: "/api/v{apiVersion}/orgs/{orgId}/workflows",
  httpMethod: "POST",
  responses: {
    200: {
      bodyMapper: { type: { name: "Boolean" } }
    }
  },
  requestBody: Parameters.body2,
  urlParameters: [Parameters.$host, Parameters.apiVersion, Parameters.orgId],
  headerParameters: [Parameters.contentType, Parameters.accept],
  mediaType: "json",
  serializer
};
const executionCreateOperationSpec: coreClient.OperationSpec = {
  path: "/api/v{apiVersion}/orgs/{orgId}/workflows/{id}/executions",
  httpMethod: "POST",
  responses: {
    200: {
      bodyMapper: Mappers.ExecutionDto
    }
  },
  urlParameters: [
    Parameters.$host,
    Parameters.apiVersion,
    Parameters.id,
    Parameters.orgId
  ],
  headerParameters: [Parameters.accept],
  serializer
};
const executionGetOperationSpec: coreClient.OperationSpec = {
  path: "/api/v{apiVersion}/orgs/{orgId}/executions/{id}",
  httpMethod: "GET",
  responses: {
    200: {
      bodyMapper: Mappers.ExecutionDto
    }
  },
  urlParameters: [
    Parameters.$host,
    Parameters.apiVersion,
    Parameters.id,
    Parameters.orgId
  ],
  headerParameters: [Parameters.accept],
  serializer
};
const executionResponseCreateOperationSpec: coreClient.OperationSpec = {
  path: "/api/v{apiVersion}/orgs/{orgId}/executions/{executionId}/responses",
  httpMethod: "POST",
  responses: {
    200: {
      bodyMapper: { type: { name: "Boolean" } }
    }
  },
  requestBody: Parameters.body3,
  urlParameters: [
    Parameters.$host,
    Parameters.apiVersion,
    Parameters.orgId,
    Parameters.executionId
  ],
  headerParameters: [Parameters.contentType, Parameters.accept],
  mediaType: "json",
  serializer
};
const taskListOperationSpec: coreClient.OperationSpec = {
  path: "/api/v{apiVersion}/orgs/{orgId}/tasks",
  httpMethod: "GET",
  responses: {
    200: {
      bodyMapper: {
        type: {
          name: "Sequence",
          element: { type: { name: "Composite", className: "TaskDto" } }
        }
      }
    }
  },
  urlParameters: [Parameters.$host, Parameters.apiVersion, Parameters.orgId],
  headerParameters: [Parameters.accept],
  serializer
};
const executionAttachmentCreateOperationSpec: coreClient.OperationSpec = {
  path: "/api/v{apiVersion}/orgs/{orgId}/executions/{executionId}/attachments",
  httpMethod: "POST",
  responses: {
    200: {
      bodyMapper: Mappers.ExecutionAttachmentDto
    }
  },
  requestBody: Parameters.data,
  urlParameters: [
    Parameters.$host,
    Parameters.apiVersion,
    Parameters.orgId,
    Parameters.executionId
  ],
  headerParameters: [
    Parameters.accept1,
    Parameters.contentType1,
    Parameters.contentLength,
    Parameters.xSwFilename
  ],
  mediaType: "binary",
  serializer
};
const executionAttachmentListOperationSpec: coreClient.OperationSpec = {
  path: "/api/v{apiVersion}/orgs/{orgId}/executions/{executionId}/attachments",
  httpMethod: "GET",
  responses: {
    200: {
      bodyMapper: {
        type: {
          name: "Sequence",
          element: {
            type: { name: "Composite", className: "ExecutionAttachmentDto" }
          }
        }
      }
    }
  },
  urlParameters: [
    Parameters.$host,
    Parameters.apiVersion,
    Parameters.orgId,
    Parameters.executionId
  ],
  headerParameters: [Parameters.accept],
  serializer
};
const executionStepAttachmentCreateOperationSpec: coreClient.OperationSpec = {
  path:
    "/api/v{apiVersion}/orgs/{orgId}/executions/{executionId}/steps/{stepId}/attachments",
  httpMethod: "POST",
  responses: {
    200: {
      bodyMapper: Mappers.ExecutionAttachmentDto
    }
  },
  requestBody: Parameters.data,
  urlParameters: [
    Parameters.$host,
    Parameters.apiVersion,
    Parameters.orgId,
    Parameters.executionId,
    Parameters.stepId
  ],
  headerParameters: [
    Parameters.accept1,
    Parameters.contentType1,
    Parameters.contentLength,
    Parameters.xSwFilename
  ],
  mediaType: "binary",
  serializer
};
const executionStepAttachmentListOperationSpec: coreClient.OperationSpec = {
  path:
    "/api/v{apiVersion}/orgs/{orgId}/executions/{executionId}/steps/{stepId}/attachments",
  httpMethod: "GET",
  responses: {
    200: {
      bodyMapper: {
        type: {
          name: "Sequence",
          element: {
            type: { name: "Composite", className: "ExecutionAttachmentDto" }
          }
        }
      }
    }
  },
  urlParameters: [
    Parameters.$host,
    Parameters.apiVersion,
    Parameters.orgId,
    Parameters.executionId,
    Parameters.stepId
  ],
  headerParameters: [Parameters.accept],
  serializer
};
const orgGetByIdOperationSpec: coreClient.OperationSpec = {
  path: "/api/v{apiVersion}/orgs/{id}",
  httpMethod: "GET",
  responses: {
    200: {
      bodyMapper: Mappers.OrgDto
    }
  },
  urlParameters: [Parameters.$host, Parameters.apiVersion, Parameters.id1],
  headerParameters: [Parameters.accept],
  serializer
};
const runbookListByOrgOperationSpec: coreClient.OperationSpec = {
  path: "/api/v{apiVersion}/orgs/{org}/runbooks",
  httpMethod: "GET",
  responses: {
    200: {
      bodyMapper: {
        type: {
          name: "Sequence",
          element: { type: { name: "Composite", className: "RunbookDto" } }
        }
      }
    }
  },
  urlParameters: [Parameters.$host, Parameters.apiVersion, Parameters.org],
  headerParameters: [Parameters.accept],
  serializer
};
const runbookListByOrgAndWorkspaceOperationSpec: coreClient.OperationSpec = {
  path: "/api/v{apiVersion}/orgs/{org}/{workspace}/runbooks",
  httpMethod: "GET",
  responses: {
    200: {
      bodyMapper: {
        type: {
          name: "Sequence",
          element: { type: { name: "Composite", className: "RunbookDto" } }
        }
      }
    }
  },
  urlParameters: [
    Parameters.$host,
    Parameters.apiVersion,
    Parameters.org,
    Parameters.workspace
  ],
  headerParameters: [Parameters.accept],
  serializer
};
const runbookCreateOperationSpec: coreClient.OperationSpec = {
  path: "/api/v{apiVersion}/orgs/{org}/{workspace}/runbooks",
  httpMethod: "POST",
  responses: {
    201: {
      bodyMapper: Mappers.RunbookDto
    }
  },
  requestBody: Parameters.body4,
  urlParameters: [
    Parameters.$host,
    Parameters.apiVersion,
    Parameters.org,
    Parameters.workspace
  ],
  headerParameters: [Parameters.contentType, Parameters.accept],
  mediaType: "json",
  serializer
};
const runbookGetOperationSpec: coreClient.OperationSpec = {
  path: "/api/v{apiVersion}/runbooks/{id}",
  httpMethod: "GET",
  responses: {
    200: {
      bodyMapper: Mappers.RunbookDto
    }
  },
  urlParameters: [Parameters.$host, Parameters.apiVersion, Parameters.id],
  headerParameters: [Parameters.accept],
  serializer
};
const runbookUpdateOperationSpec: coreClient.OperationSpec = {
  path: "/api/v{apiVersion}/runbooks/{id}",
  httpMethod: "PUT",
  responses: {
    200: {
      bodyMapper: Mappers.RunbookDto
    }
  },
  requestBody: Parameters.body5,
  urlParameters: [Parameters.$host, Parameters.apiVersion, Parameters.id],
  headerParameters: [Parameters.contentType, Parameters.accept],
  mediaType: "json",
  serializer
};
const runbookDeleteOperationSpec: coreClient.OperationSpec = {
  path: "/api/v{apiVersion}/runbooks/{id}",
  httpMethod: "DELETE",
  responses: { 200: {} },
  urlParameters: [Parameters.$host, Parameters.apiVersion, Parameters.id],
  serializer
};
const runbookPathOperationSpec: coreClient.OperationSpec = {
  path: "/api/v{apiVersion}/runbooks/{id}/path",
  httpMethod: "GET",
  responses: { 200: {} },
  urlParameters: [Parameters.$host, Parameters.apiVersion, Parameters.id],
  serializer
};
const runbookMoveOperationSpec: coreClient.OperationSpec = {
  path: "/api/v{apiVersion}/runbooks/{id}/move",
  httpMethod: "POST",
  responses: {
    200: {
      bodyMapper: Mappers.RunbookDto
    }
  },
  requestBody: Parameters.body6,
  urlParameters: [Parameters.$host, Parameters.apiVersion, Parameters.id],
  headerParameters: [Parameters.contentType, Parameters.accept],
  mediaType: "json",
  serializer
};
const runbookExecuteOperationSpec: coreClient.OperationSpec = {
  path: "/api/v{apiVersion}/orgs/{org}/runbooks/{id}/execute",
  httpMethod: "POST",
  responses: {
    200: {
      bodyMapper: Mappers.RunbookExecutionDto
    }
  },
  urlParameters: [
    Parameters.$host,
    Parameters.apiVersion,
    Parameters.id,
    Parameters.org
  ],
  headerParameters: [Parameters.accept],
  serializer
};
const runbookExecutionGetOperationSpec: coreClient.OperationSpec = {
  path: "/api/v{apiVersion}/orgs/{org}/runbooks/{id}/executions/{executionId}",
  httpMethod: "GET",
  responses: {
    200: {
      bodyMapper: Mappers.RunbookExecutionDto
    }
  },
  queryParameters: [Parameters.runbookId],
  urlParameters: [
    Parameters.$host,
    Parameters.apiVersion,
    Parameters.org,
    Parameters.executionId,
    Parameters.id2
  ],
  headerParameters: [Parameters.accept],
  serializer
};
const runbookExecutionListOperationSpec: coreClient.OperationSpec = {
  path: "/api/v{apiVersion}/orgs/{org}/runbooks/{id}/executions",
  httpMethod: "GET",
  responses: {
    200: {
      bodyMapper: {
        type: {
          name: "Sequence",
          element: {
            type: { name: "Composite", className: "RunbookExecutionDto" }
          }
        }
      }
    }
  },
  urlParameters: [
    Parameters.$host,
    Parameters.apiVersion,
    Parameters.id,
    Parameters.org
  ],
  headerParameters: [Parameters.accept],
  serializer
};
const runbookPublishOperationSpec: coreClient.OperationSpec = {
  path: "/api/v{apiVersion}/orgs/{org}/runbooks/{id}/publish",
  httpMethod: "POST",
  responses: {
    200: {
      bodyMapper: { type: { name: "Boolean" } }
    }
  },
  urlParameters: [
    Parameters.$host,
    Parameters.apiVersion,
    Parameters.id,
    Parameters.org
  ],
  headerParameters: [Parameters.accept],
  serializer
};
const runbookSearchOperationSpec: coreClient.OperationSpec = {
  path: "/api/v{apiVersion}/orgs/{org}/runbooks/search",
  httpMethod: "GET",
  responses: {
    200: {
      bodyMapper: {
        type: {
          name: "Sequence",
          element: { type: { name: "Composite", className: "RunbookFtsDto" } }
        }
      }
    }
  },
  queryParameters: [Parameters.search],
  urlParameters: [Parameters.$host, Parameters.apiVersion, Parameters.org],
  headerParameters: [Parameters.accept],
  serializer
};
const workspaceListOperationSpec: coreClient.OperationSpec = {
  path: "/api/v{apiVersion}/orgs/{org}/workspaces",
  httpMethod: "GET",
  responses: {
    200: {
      bodyMapper: {
        type: {
          name: "Sequence",
          element: { type: { name: "Composite", className: "WorkspaceDto" } }
        }
      }
    }
  },
  urlParameters: [Parameters.$host, Parameters.apiVersion, Parameters.org],
  headerParameters: [Parameters.accept],
  serializer
};
const workspaceCreateOperationSpec: coreClient.OperationSpec = {
  path: "/api/v{apiVersion}/orgs/{org}/workspaces",
  httpMethod: "POST",
  responses: {
    201: {
      bodyMapper: Mappers.WorkspaceDto
    }
  },
  requestBody: Parameters.body7,
  urlParameters: [Parameters.$host, Parameters.apiVersion, Parameters.org],
  headerParameters: [Parameters.contentType, Parameters.accept],
  mediaType: "json",
  serializer
};
const workspaceGetOperationSpec: coreClient.OperationSpec = {
  path: "/api/v{apiVersion}/workspaces/{id}",
  httpMethod: "GET",
  responses: {
    200: {
      bodyMapper: Mappers.WorkspaceDto
    }
  },
  urlParameters: [Parameters.$host, Parameters.apiVersion, Parameters.id1],
  headerParameters: [Parameters.accept],
  serializer
};
const workspaceUpdateOperationSpec: coreClient.OperationSpec = {
  path: "/api/v{apiVersion}/workspaces/{id}",
  httpMethod: "PUT",
  responses: { 200: {} },
  requestBody: Parameters.body8,
  urlParameters: [Parameters.$host, Parameters.apiVersion, Parameters.id1],
  headerParameters: [Parameters.contentType],
  mediaType: "json",
  serializer
};
