import createClient, {
  type Client,
  type ClientOptions,
  type ClientPathsWithMethod,
  type FetchResponse,
  type MaybeOptionalInit,
} from 'openapi-fetch';

export class ApiError extends Error {
  readonly status: number;
  readonly code?: string;
  readonly problem?: unknown;

  constructor(status: number, message: string, code?: string, problem?: unknown) {
    super(message);
    this.status = status;
    this.code = code;
    this.problem = problem;
  }
}

const problemPrefix = 'urn:umbrine:problem:';

function problemCode(problem: unknown) {
  const type =
    problem && typeof problem === 'object' && 'type' in problem ? problem.type : undefined;
  return typeof type === 'string' && type.startsWith(problemPrefix)
    ? type.slice(problemPrefix.length)
    : undefined;
}

type RequestMethod = 'get' | 'post' | 'put' | 'patch' | 'delete' | 'head' | 'options' | 'trace';
type RequiredKeys<Options> = {
  [Key in keyof Options]: {} extends Pick<Options, Key> ? never : Key;
}[keyof Options];
type RequestInit<Options> = Options & Record<string, unknown>;
type ResponseBody<Operation extends object, Init> = Extract<
  FetchResponse<Operation, Init, `${string}/${string}`>,
  { data: unknown }
>['data'];

export function createDataClient<Paths extends object>(
  options: ClientOptions,
  messageForProblem: (code?: string) => string,
) {
  const raw = createClient<Paths>(options);
  const httpError = (status: number, problem: unknown) => {
    const code = problemCode(problem);
    return new ApiError(status, messageForProblem(code), code, problem);
  };
  raw.use({
    async onResponse({ response }) {
      if (response.ok) return;

      const problem: unknown = await response.json().catch(() => undefined);
      throw httpError(response.status, problem);
    },
  });
  const request = raw.request.bind(raw) as (
    method: RequestMethod,
    path: PropertyKey,
    init?: unknown,
  ) => Promise<{ data?: unknown; error?: unknown; response: Response }>;

  const method =
    <Verb extends RequestMethod>(verb: Verb) =>
    async <
      Path extends ClientPathsWithMethod<Client<Paths>, Verb>,
      Init extends MaybeOptionalInit<Paths[Path], Verb & keyof Paths[Path]>,
    >(
      path: Path,
      ...init: RequiredKeys<Init> extends undefined ? [RequestInit<Init>?] : [RequestInit<Init>]
    ) => {
      const result = await request(verb, path, ...init);
      // A response returned by onRequest bypasses onResponse.
      if (!result.response.ok) throw httpError(result.response.status, result.error);
      return result.data as ResponseBody<
        Extract<Paths[Path][Verb & keyof Paths[Path]], object>,
        Init
      >;
    };

  return {
    GET: method('get'),
    POST: method('post'),
    PUT: method('put'),
    PATCH: method('patch'),
    DELETE: method('delete'),
    HEAD: method('head'),
    OPTIONS: method('options'),
    TRACE: method('trace'),
    raw,
    use: raw.use.bind(raw),
    eject: raw.eject.bind(raw),
  };
}
