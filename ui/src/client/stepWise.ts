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
  RunbookListOptionalParams,
  RunbookListResponse,
  RunbookCreateOptionalParams,
  RunbookCreateResponse,
  RunbookGetOptionalParams,
  RunbookGetResponse,
  RunbookUpdateOptionalParams,
  RunbookDeleteOptionalParams
} from "./models";

export class StepWise extends coreClient.ServiceClient {
  $host: string;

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

  /** @param options The options parameters. */
  runbookList(
    options?: RunbookListOptionalParams
  ): Promise<RunbookListResponse> {
    return this.sendOperationRequest({ options }, runbookListOperationSpec);
  }

  /** @param options The options parameters. */
  runbookCreate(
    options?: RunbookCreateOptionalParams
  ): Promise<RunbookCreateResponse> {
    return this.sendOperationRequest({ options }, runbookCreateOperationSpec);
  }

  /**
   * @param id
   * @param options The options parameters.
   */
  runbookGet(
    id: number,
    options?: RunbookGetOptionalParams
  ): Promise<RunbookGetResponse> {
    return this.sendOperationRequest({ id, options }, runbookGetOperationSpec);
  }

  /**
   * @param id
   * @param options The options parameters.
   */
  runbookUpdate(
    id: number,
    options?: RunbookUpdateOptionalParams
  ): Promise<void> {
    return this.sendOperationRequest(
      { id, options },
      runbookUpdateOperationSpec
    );
  }

  /**
   * @param id
   * @param options The options parameters.
   */
  runbookDelete(
    id: number,
    options?: RunbookDeleteOptionalParams
  ): Promise<void> {
    return this.sendOperationRequest(
      { id, options },
      runbookDeleteOperationSpec
    );
  }
}
// Operation Specifications
const serializer = coreClient.createSerializer(Mappers, /* isXml */ false);

const authLoginOperationSpec: coreClient.OperationSpec = {
  path: "/api/auth/login",
  httpMethod: "POST",
  responses: {
    200: {
      bodyMapper: { type: { name: "Boolean" } }
    },
    401: {
      bodyMapper: { type: { name: "Boolean" } }
    }
  },
  requestBody: Parameters.body,
  urlParameters: [Parameters.$host],
  headerParameters: [Parameters.contentType, Parameters.accept],
  mediaType: "json",
  serializer
};
const authLogoutOperationSpec: coreClient.OperationSpec = {
  path: "/api/auth/logout",
  httpMethod: "POST",
  responses: {
    200: {
      bodyMapper: { type: { name: "Boolean" } }
    }
  },
  urlParameters: [Parameters.$host],
  headerParameters: [Parameters.accept],
  serializer
};
const authRegisterOperationSpec: coreClient.OperationSpec = {
  path: "/api/auth/register",
  httpMethod: "POST",
  responses: {
    200: {
      bodyMapper: { type: { name: "Boolean" } }
    }
  },
  requestBody: Parameters.body1,
  urlParameters: [Parameters.$host],
  headerParameters: [Parameters.contentType, Parameters.accept],
  mediaType: "json",
  serializer
};
const runbookListOperationSpec: coreClient.OperationSpec = {
  path: "/api/runbook",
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
  urlParameters: [Parameters.$host],
  headerParameters: [Parameters.accept],
  serializer
};
const runbookCreateOperationSpec: coreClient.OperationSpec = {
  path: "/api/runbook",
  httpMethod: "POST",
  responses: {
    201: {
      bodyMapper: Mappers.RunbookDto
    }
  },
  requestBody: Parameters.body2,
  urlParameters: [Parameters.$host],
  headerParameters: [Parameters.contentType, Parameters.accept],
  mediaType: "json",
  serializer
};
const runbookGetOperationSpec: coreClient.OperationSpec = {
  path: "/api/runbook/{id}",
  httpMethod: "GET",
  responses: {
    200: {
      bodyMapper: Mappers.RunbookDto
    }
  },
  urlParameters: [Parameters.$host, Parameters.id],
  headerParameters: [Parameters.accept],
  serializer
};
const runbookUpdateOperationSpec: coreClient.OperationSpec = {
  path: "/api/runbook/{id}",
  httpMethod: "PUT",
  responses: { 200: {} },
  requestBody: Parameters.body3,
  urlParameters: [Parameters.$host, Parameters.id],
  headerParameters: [Parameters.contentType],
  mediaType: "json",
  serializer
};
const runbookDeleteOperationSpec: coreClient.OperationSpec = {
  path: "/api/runbook/{id}",
  httpMethod: "DELETE",
  responses: { 200: {} },
  urlParameters: [Parameters.$host, Parameters.id],
  serializer
};
