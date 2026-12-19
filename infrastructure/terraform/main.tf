terraform {
  required_version = ">= 1.8"
  required_providers {
    aws = { source = "hashicorp/aws", version = "~> 6.0" }
  }
}

variable "region" { type = string }
variable "subnet_id" { type = string }
variable "ami_id" { type = string }
variable "instance_profile" { type = string }
variable "edge_security_group" { type = string }

provider "aws" { region = var.region }

resource "aws_ecr_repository" "service" {
  for_each             = toset(["admin", "game", "api", "nginx"])
  name                 = "ar-strike/${each.key}"
  image_tag_mutability = "IMMUTABLE"
  image_scanning_configuration { scan_on_push = true }
}

resource "aws_instance" "staging" {
  ami                         = var.ami_id
  instance_type               = "t3.medium"
  subnet_id                   = var.subnet_id
  associate_public_ip_address = false
  vpc_security_group_ids      = [var.edge_security_group]
  iam_instance_profile        = var.instance_profile
  metadata_options { http_tokens = "required" }
  root_block_device {
    encrypted   = true
    volume_type = "gp3"
    volume_size = 32
  }
  tags = { Name = "ar-strike-staging" }
}

output "instance_id" { value = aws_instance.staging.id }
output "registries" { value = { for k, r in aws_ecr_repository.service : k => r.repository_url } }
