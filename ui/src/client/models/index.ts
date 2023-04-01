import * as coreClient from "@azure/core-client";
import * as coreRestPipeline from "@azure/core-rest-pipeline";

export interface AuthLoginDto {
  userName: string;
  password: string;
  rememberMe?: boolean;
}

export interface UserDto {
  userName: string;
  orgId: number;
}

export interface AuthRegisterDto {
  email: string;
  password: string;
  orgId: number;
}

export interface FileInfoDto {
  id: string;
  mediaType: string;
  fileName?: string;
  url: string;
}

export interface RunbookDto {
  id: number;
  name: string;
  orgId: number;
  workspaceId: number;
  docId: number;
}

export interface RunbookCreateDto {
  name: string;
}

export interface WorkspaceDto {
  id: number;
  name: string;
  orgId: number;
}

export interface WorkspaceCreateDto {
  name: string;
}

export interface FileCreateDto {
  org: number;
  length: number;
  mediaType: string;
  fileName: string;
}

/** Optional parameters. */
export interface AuthLoginOptionalParams extends coreClient.OperationOptions {}

/** Contains response data for the authLogin operation. */
export type AuthLoginResponse = UserDto;

/** Optional parameters. */
export interface AuthLogoutOptionalParams extends coreClient.OperationOptions {}

/** Contains response data for the authLogout operation. */
export type AuthLogoutResponse = {
  /** The parsed response body. */
  body: boolean;
};

/** Optional parameters. */
export interface AuthRegisterOptionalParams
  extends coreClient.OperationOptions {}

/** Contains response data for the authRegister operation. */
export type AuthRegisterResponse = {
  /** The parsed response body. */
  body: boolean;
};

/** Optional parameters. */
export interface DocAttachmentCreateOptionalParams
  extends coreClient.OperationOptions {
  data?: coreRestPipeline.RequestBodyType;
  xSwFilename?: string;
}

/** Contains response data for the docAttachmentCreate operation. */
export type DocAttachmentCreateResponse = FileInfoDto;

/** Optional parameters. */
export interface FileGetOptionalParams extends coreClient.OperationOptions {
  data?: coreRestPipeline.RequestBodyType;
  xSwFilename?: string;
}

/** Optional parameters. */
export interface FileCreateInOrgOptionalParams
  extends coreClient.OperationOptions {
  data?: coreRestPipeline.RequestBodyType;
  xSwFilename?: string;
}

/** Contains response data for the fileCreateInOrg operation. */
export type FileCreateInOrgResponse = FileInfoDto;

/** Optional parameters. */
export interface RunbookListByOrgOptionalParams
  extends coreClient.OperationOptions {}

/** Contains response data for the runbookListByOrg operation. */
export type RunbookListByOrgResponse = RunbookDto[];

/** Optional parameters. */
export interface RunbookListByOrgAndWorkspaceOptionalParams
  extends coreClient.OperationOptions {}

/** Contains response data for the runbookListByOrgAndWorkspace operation. */
export type RunbookListByOrgAndWorkspaceResponse = RunbookDto[];

/** Optional parameters. */
export interface RunbookCreateOptionalParams
  extends coreClient.OperationOptions {
  body?: RunbookCreateDto;
}

/** Contains response data for the runbookCreate operation. */
export type RunbookCreateResponse = RunbookDto;

/** Optional parameters. */
export interface RunbookGetOptionalParams extends coreClient.OperationOptions {}

/** Contains response data for the runbookGet operation. */
export type RunbookGetResponse = RunbookDto;

/** Optional parameters. */
export interface RunbookUpdateOptionalParams
  extends coreClient.OperationOptions {
  body?: RunbookCreateDto;
}

/** Optional parameters. */
export interface RunbookDeleteOptionalParams
  extends coreClient.OperationOptions {}

/** Optional parameters. */
export interface WorkspaceListOptionalParams
  extends coreClient.OperationOptions {}

/** Contains response data for the workspaceList operation. */
export type WorkspaceListResponse = WorkspaceDto[];

/** Optional parameters. */
export interface WorkspaceCreateOptionalParams
  extends coreClient.OperationOptions {
  body?: WorkspaceCreateDto;
}

/** Contains response data for the workspaceCreate operation. */
export type WorkspaceCreateResponse = WorkspaceDto;

/** Optional parameters. */
export interface WorkspaceGetOptionalParams
  extends coreClient.OperationOptions {}

/** Contains response data for the workspaceGet operation. */
export type WorkspaceGetResponse = WorkspaceDto;

/** Optional parameters. */
export interface WorkspaceUpdateOptionalParams
  extends coreClient.OperationOptions {
  body?: WorkspaceCreateDto;
}

/** Optional parameters. */
export interface StepWiseOptionalParams
  extends coreClient.ServiceClientOptions {
  /** Overrides client endpoint. */
  endpoint?: string;
}
