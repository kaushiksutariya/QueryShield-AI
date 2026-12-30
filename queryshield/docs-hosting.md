# Hosted demo

Render free Docker deployment (render.yaml in repository root). Select only the free instance and do not add paid resources. The public mode serves the compiled React bundle and API from the same origin. It allows up to 8,000 SQL characters, 20 requests per minute globally, a single isolated parser process, a five-second timeout and a worker managed heap cap. SQL is never executed, stored or logged by the application. Do not submit confidential SQL.

Free services may sleep or restart. This is an experimental demo, not production-grade security isolation; resource limits reduce risk but do not eliminate denial of service. Keep dependency versions up to date and disable the demo if instability occurs. Run the container smoke workflow before deploying.
