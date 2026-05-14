# Frontend Dockerfile — build with Node, serve with nginx
FROM node:18-alpine AS build
WORKDIR /app

# Install dependencies
COPY package*.json ./
RUN npm ci --silent

# Copy source and build
COPY . .
RUN npm run build -- --configuration production

# Production image
FROM nginx:alpine AS runtime
# Remove default nginx content
RUN rm -rf /usr/share/nginx/html/*
# Copy built files from builder (Angular default output path is /dist/<project-name>)
COPY --from=build /app/dist/my-app /usr/share/nginx/html

# Expose port 80
EXPOSE 80
CMD ["nginx", "-g", "daemon off;"]
